using FacilityHub.DataContext;
using FacilityHub.Enums;
using FacilityHub.Extensions;
using FacilityHub.Models.Data;
using FacilityHub.Models.DTOs;
using FacilityHub.Models.Request;
using FacilityHub.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace FacilityHub.Services.Implementations;

public class IssueService(FacilityHubDbContext dbContext) : IIssueService
{
    public async Task<PagedResult<Issue>> GetAll(Guid userId, IssueListReq query)
    {
        var managedFacilityIds = await GetManagedFacilityIds(userId);
        var issues = dbContext.Issues
            .AsNoTracking()
            .Where(x =>
                // you are referenced in the issue
                x.FiledBy.User!.Id == userId
                // or you manage the facility the report is on
                || managedFacilityIds.Contains(x.Facility.Id)
            );

        if (query.Status is { } status)
            issues = issues.Where(x => x.Status == status);

        if (query.FacilityId is { } facilityId)
            issues = issues.Where(x => x.Facility.Id == facilityId);

        if (query.FiledFrom is { } filedFrom)
        {
            var start = new DateTimeOffset(filedFrom.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);
            issues = issues.Where(x => x.FiledAt >= start);
        }

        if (query.FiledTo is { } filedTo)
        {
            var endExclusive = new DateTimeOffset(filedTo.AddDays(1).ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);
            issues = issues.Where(x => x.FiledAt < endExclusive);
        }

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var pattern = SearchPattern.Contains(query.Search);
            issues = issues.Where(x =>
                EF.Functions.ILike(x.Code, pattern, "\\")
                || EF.Functions.ILike(x.Description, pattern, "\\"));
        }

        var totalCount = await issues.CountAsync();
        var items = await issues
            .Include(x => x.Facility)
            .Include(x => x.FiledBy)
            .OrderByDescending(x => x.FiledAt)
            .ThenBy(x => x.Id)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync();

        return new PagedResult<Issue>(items, totalCount);
    }

    public async Task<List<Issue>> GetAllForFacility(Guid userId, Guid facilityId)
    {
        var managedFacilityIds = await GetManagedFacilityIds(userId);
        return await dbContext.Issues
            .AsNoTracking()
            .Where(x => x.Facility.Id == facilityId)
            .Where(x =>
                // you are referenced in the issue
                x.FiledBy.User!.Id == userId
                // or you manage the facility the report is on
                || managedFacilityIds.Contains(x.Facility.Id)
            )
            .ToListAsync();
    }

    public async Task<Issue?> FindById(Guid userId, Guid issueId)
    {
        var managedFacilityIds = await GetManagedFacilityIds(userId);
        return await dbContext.Issues
            .Include(x => x.Facility)
            .Include(x => x.FiledBy)
            .Include(x => x.FiledBy.User)
            .Where(x =>
                // you are referenced in the issue
                x.FiledBy.User!.Id == userId
                // or you manage the facility the report is on
                || managedFacilityIds.Contains(x.Facility.Id)
            )
            .FirstOrDefaultAsync(x => x.Id == issueId);
    }

    public async Task<Issue> Create(Facility facility, DateTimeOffset occurredAt, string description,
        string location, string? remedialAction)
    {
        var issue = facility.ReportIssue(occurredAt, description, location, remedialAction);
        await dbContext.SaveChangesAsync();

        return issue;
    }

    public async Task<List<Document>> GetAllDocuments(Guid userId, Guid issueId)
    {
        var managedFacilityIds = await GetManagedFacilityIds(userId);
        return await dbContext.Issues
            .Where(x =>
                // you are referenced in the issue
                x.FiledBy.User!.Id == userId
                // or you manage the facility the report is on
                || managedFacilityIds.Contains(x.Facility.Id)
            )
            .Where(x => x.Id == issueId)
            .SelectMany(x => x.Documents)
            .ToListAsync();
    }

    public async Task<Document?> FindDocument(Guid userId, Guid issueId, Guid documentId)
    {
        var managedFacilityIds = await GetManagedFacilityIds(userId);
        return await dbContext.Issues
            .Where(x => x.Id == issueId)
            .Where(x =>
                // you are referenced in the issue
                x.FiledBy.User!.Id == userId
                // or you manage the facility the report is on
                || managedFacilityIds.Contains(x.Facility.Id)
            )
            .SelectMany(x => x.Documents)
            .FirstOrDefaultAsync(x => x.Id == documentId);
    }

    public async Task<Document> AddDocument(Issue issue, User user, DocumentType documentType,
        IUploadResult details)
    {
        var document = new Document(
            details.FileName,
            documentType,
            details.Size,
            details.Id,
            details.Url,
            details.MimeType,
            user
        );
        issue.AddDocument(document);
        await dbContext.SaveChangesAsync();

        return document;
    }

    public async Task MarkAsValidated(Issue issue, User manager, string? notes)
    {
        issue.Validate(manager, notes);
        await dbContext.SaveChangesAsync();
    }

    public async Task ScheduleRepair(Issue issue, User manager, string? notes, string? repairerName,
        string? repairerPhoneNumber)
    {
        issue.ScheduleRepair(manager, notes, repairerName, repairerPhoneNumber);
        await dbContext.SaveChangesAsync();
    }

    public async Task MarkAsDuplicate(Issue issue, User manager, string? notes)
    {
        issue.MarkAsDuplicate(manager, notes);
        await dbContext.SaveChangesAsync();
    }

    public async Task MarkAsRepaired(Issue issue, User manager, string? notes)
    {
        issue.MarkRepaired(manager, notes);
        await dbContext.SaveChangesAsync();
    }

    public async Task MarkAsResolved(Issue issue, User tenantUser)
    {
        issue.Close(tenantUser);
        await dbContext.SaveChangesAsync();
    }

    public async Task<List<IssueLogEntry>> GetLogs(Guid userId, Guid issueId)
    {
        var managedFacilityIds = await GetManagedFacilityIds(userId);
        var issues = await dbContext.Issues
            .Where(x =>
                // you are referenced in the issue
                x.FiledBy.User!.Id == userId
                // or you manage the facility the report is on
                || managedFacilityIds.Contains(x.Facility.Id)
            )
            .Where(x => x.Id == issueId)
            .ToListAsync();

        return issues
            .SelectMany(x => x.Log)
            .OrderByDescending(x => x.LoggedAt)
            .ToList();
    }

    #region Private Helpers

    private Task<List<Guid>> GetManagedFacilityIds(Guid userId) => dbContext.Facilities
        .AsNoTracking()
        .Where(x => x.Owners.Any(y => y.Id == userId)
                    || x.Managers.Any(y => y.Id == userId)
        )
        .Select(x => x.Id)
        .ToListAsync();

    #endregion
}
