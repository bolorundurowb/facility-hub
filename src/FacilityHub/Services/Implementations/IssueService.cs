using FacilityHub.DataContext;
using FacilityHub.Enums;
using FacilityHub.Models.Data;
using FacilityHub.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace FacilityHub.Services.Implementations;

public class IssueService(FacilityHubDbContext dbContext) : IIssueService
{
    public async Task<List<Issue>> GetAll(Guid userId)
    {
        var managedFacilityIds = await GetManagedFacilityIds(userId);
        return await dbContext.Issues
            .AsNoTracking()
            .Include(x => x.Facility)
            .Include(x => x.FiledBy)
            .Include(x => x.FiledBy!.User)
            .Include(x => x.Filer)
            .Where(x =>
                // you filed the issue, or you are the tenant it was filed against
                x.Filer!.Id == userId
                || x.FiledBy!.User!.Id == userId
                // or you manage the facility the report is on
                || managedFacilityIds.Contains(x.Facility.Id)
            )
            .ToListAsync();
    }

    public async Task<List<Issue>> GetAllForFacility(Guid userId, Guid facilityId)
    {
        var managedFacilityIds = await GetManagedFacilityIds(userId);
        return await dbContext.Issues
            .AsNoTracking()
            .Include(x => x.FiledBy)
            .Include(x => x.Filer)
            .Where(x => x.Facility.Id == facilityId)
            .Where(x =>
                // you filed the issue, or you are the tenant it was filed against
                x.Filer!.Id == userId
                || x.FiledBy!.User!.Id == userId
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
            .ThenInclude(x => x.Owners)
            .Include(x => x.Facility)
            .ThenInclude(x => x.Managers)
            .Include(x => x.FiledBy)
            .Include(x => x.FiledBy!.User)
            .Include(x => x.Filer)
            .Where(x =>
                // you filed the issue, or you are the tenant it was filed against
                x.Filer!.Id == userId
                || x.FiledBy!.User!.Id == userId
                // or you manage the facility the report is on
                || managedFacilityIds.Contains(x.Facility.Id)
            )
            .FirstOrDefaultAsync(x => x.Id == issueId);
    }

    public async Task<Issue> Create(Facility facility, User filer, DateTimeOffset occurredAt, string description,
        string location, string? remedialAction)
    {
        var issue = facility.ReportIssue(filer, occurredAt, description, location, remedialAction);
        await dbContext.SaveChangesAsync();

        return issue;
    }

    public async Task<List<Document>> GetAllDocuments(Guid userId, Guid issueId)
    {
        var managedFacilityIds = await GetManagedFacilityIds(userId);
        return await dbContext.Issues
            .Where(x =>
                // you filed the issue, or you are the tenant it was filed against
                x.Filer!.Id == userId
                || x.FiledBy!.User!.Id == userId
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
                // you filed the issue, or you are the tenant it was filed against
                x.Filer!.Id == userId
                || x.FiledBy!.User!.Id == userId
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
                // you filed the issue, or you are the tenant it was filed against
                x.Filer!.Id == userId
                || x.FiledBy!.User!.Id == userId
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
