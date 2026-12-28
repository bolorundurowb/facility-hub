using FacilityHub.DataContext;
using FacilityHub.Enums;
using FacilityHub.Extensions;
using FacilityHub.Helpers;
using FacilityHub.Models.Data;
using FacilityHub.Models.DTOs;
using FacilityHub.Models.Email;
using FacilityHub.Models.Request;
using FacilityHub.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace FacilityHub.Services.Implementations;

public class IssueService(
    FacilityHubDbContext dbContext,
    IMediaHandlerService mediaHandlerService,
    IEmailService emailService,
    ILogger<IssueService> logger) : IIssueService
{
    public async Task<PagedResult<Issue>> GetAll(Guid userId, IssueListReq query)
    {
        var managedFacilityIds = await GetManagedFacilityIds(userId);
        var issues = dbContext.Issues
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
        string location, string? remedialAction, IssuePriority priority, IssueCategory category)
    {
        var issue = facility.ReportIssue(filer, occurredAt, description, location, remedialAction, priority,
            category);
        await dbContext.SaveChangesAsync();
        await NotifyStatusChanged(issue, filer);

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

        if (mediaHandlerService.ServesThroughApplication)
        {
            document.SetUrl($"/api/issues/{issue.Id}/documents/{document.Id}/content");
            await dbContext.SaveChangesAsync();
        }

        return document;
    }

    public async Task MarkAsValidated(Issue issue, User manager, string? notes)
    {
        issue.Validate(manager, notes);
        await dbContext.SaveChangesAsync();
        await NotifyStatusChanged(issue, manager);
    }

    public async Task ScheduleRepair(Issue issue, User manager, string? notes, string? repairerName,
        string? repairerPhoneNumber, DateOnly? scheduledRepairDate, TimeOnly? scheduledRepairStartTime,
        TimeOnly? scheduledRepairEndTime)
    {
        issue.ScheduleRepair(manager, notes, repairerName, repairerPhoneNumber, scheduledRepairDate,
            scheduledRepairStartTime, scheduledRepairEndTime);
        await dbContext.SaveChangesAsync();
        await NotifyStatusChanged(issue, manager);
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
        await NotifyStatusChanged(issue, manager);
    }

    public async Task MarkAsResolved(Issue issue, User tenantUser)
    {
        issue.Close(tenantUser);
        await dbContext.SaveChangesAsync();
        await NotifyStatusChanged(issue, tenantUser);
    }

    public async Task ChangePriority(Issue issue, IssuePriority priority)
    {
        issue.ChangePriority(priority);
        await dbContext.SaveChangesAsync();
    }

    public async Task Reopen(Issue issue, User tenantUser, string reason)
    {
        issue.Reopen(tenantUser, reason);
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

    public async Task<List<IssueComment>> GetComments(Guid userId, Guid issueId)
    {
        var managedFacilityIds = await GetManagedFacilityIds(userId);
        return await dbContext.IssueComments
            .AsNoTracking()
            .Include(x => x.Author)
            .Where(x => x.Issue.Id == issueId)
            .Where(x =>
                // you filed the issue, or you are the tenant it was filed against
                x.Issue.Filer!.Id == userId
                || x.Issue.FiledBy!.User!.Id == userId
                // or you manage the facility the report is on
                || managedFacilityIds.Contains(x.Issue.Facility.Id)
            )
            .OrderBy(x => x.CreatedAt)
            .ThenBy(x => x.Id)
            .ToListAsync();
    }

    public async Task<IssueComment> AddComment(Issue issue, User author, string body)
    {
        var comment = issue.AddComment(author, body);
        await dbContext.SaveChangesAsync();

        return comment;
    }

    #region Private Helpers

    private Task<List<Guid>> GetManagedFacilityIds(Guid userId) => dbContext.Facilities
        .AsNoTracking()
        .Where(x => x.Owners.Any(y => y.Id == userId)
                    || x.Managers.Any(y => y.Id == userId)
        )
        .Select(x => x.Id)
        .ToListAsync();

    private async Task NotifyStatusChanged(Issue issue, User? actor)
    {
        try
        {
            var stored = await dbContext.Issues
                .AsNoTracking()
                .Include(x => x.Filer)
                .Include(x => x.FiledBy)
                .ThenInclude(x => x!.User)
                .Include(x => x.Facility)
                .ThenInclude(x => x.Managers)
                .Include(x => x.Facility)
                .ThenInclude(x => x.Owners)
                .FirstAsync(x => x.Id == issue.Id);

            foreach (var recipient in RecipientsFor(stored, actor))
            {
                try
                {
                    var emailMessage = await EmailTemplateHelpers.GetIssueStatusChangedEmailAsync(
                        recipient.FirstName, stored.Facility.Name, stored.Code, stored.Status, stored.Id);
                    var sent = await emailService.SendAsync(
                        new EmailRecipient(recipient.EmailAddress, recipient.Name), emailMessage);

                    if (!sent)
                    {
                        logger.LogWarning(
                            "Could not send the {Status} email for issue {IssueCode} to '{Email}'",
                            stored.Status, stored.Code, recipient.EmailAddress);
                    }
                }
                catch (Exception e)
                {
                    logger.LogError(e,
                        "Error sending the {Status} email for issue {IssueCode} to '{Email}'",
                        stored.Status, stored.Code, recipient.EmailAddress);
                }
            }
        }
        catch (Exception e)
        {
            logger.LogError(e, "Error preparing status emails for issue {IssueId}", issue.Id);
        }
    }

    private static List<NotificationRecipient> RecipientsFor(Issue issue, User? actor)
    {
        var recipients = new List<NotificationRecipient>();

        switch (issue.Status)
        {
            case IssueStatus.Filed:
                AddManagersAndOwners(recipients, issue, actor);
                break;
            case IssueStatus.Validated:
            case IssueStatus.RepairScheduled:
            case IssueStatus.Repaired:
                AddFiler(recipients, issue, actor, skipActor: true);
                break;
            case IssueStatus.Closed:
                // The filer and tenant receive a close confirmation even if they closed the issue.
                AddFiler(recipients, issue, actor, skipActor: false);
                AddManagersAndOwners(recipients, issue, actor);
                break;
        }

        return recipients
            .GroupBy(x => x.EmailAddress.Trim().ToLowerInvariant())
            .Select(x => x.First())
            .ToList();
    }

    private static void AddManagersAndOwners(List<NotificationRecipient> recipients, Issue issue, User? actor)
    {
        foreach (var user in issue.Facility.Managers.Concat(issue.Facility.Owners))
        {
            if (IsActor(user, actor))
                continue;

            recipients.Add(new NotificationRecipient(user.EmailAddress, user.FullName(), user.FirstName));
        }
    }

    private static void AddFiler(List<NotificationRecipient> recipients, Issue issue, User? actor, bool skipActor)
    {
        AddUser(recipients, issue.Filer, actor, skipActor);
        AddTenant(recipients, issue.FiledBy, actor, skipActor);
    }

    private static void AddUser(List<NotificationRecipient> recipients, User? user, User? actor, bool skipActor)
    {
        if (user is null)
            return;

        if (skipActor && IsActor(user, actor))
            return;

        recipients.Add(new NotificationRecipient(user.EmailAddress, user.FullName(), user.FirstName));
    }

    private static void AddTenant(List<NotificationRecipient> recipients, Tenant? tenant, User? actor, bool skipActor)
    {
        if (tenant is null)
            return;

        var emailAddress = tenant.User?.EmailAddress ?? tenant.EmailAddress;
        if (string.IsNullOrWhiteSpace(emailAddress))
            return;

        if (skipActor && (IsActor(tenant.User, actor) || emailAddress.EmailEquals(actor?.EmailAddress)))
            return;

        var name = tenant.User?.FullName() ?? tenant.Name;
        var firstName = tenant.User?.FirstName ?? tenant.Name.SplitName().FirstName;
        recipients.Add(new NotificationRecipient(emailAddress, name, firstName));
    }

    private static bool IsActor(User? user, User? actor) =>
        actor != null && user != null &&
        (user.Id == actor.Id || user.EmailAddress.EmailEquals(actor.EmailAddress));

    private sealed record NotificationRecipient(string EmailAddress, string? Name, string? FirstName);

    #endregion
}
