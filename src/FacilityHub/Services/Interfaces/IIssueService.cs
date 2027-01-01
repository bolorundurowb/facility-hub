using FacilityHub.Enums;
using FacilityHub.Models.Data;
using FacilityHub.Models.DTOs;
using FacilityHub.Models.Request;

namespace FacilityHub.Services.Interfaces;

public interface IIssueService
{
    Task<PagedResult<Issue>> GetAll(Guid userId, IssueListReq query);

    Task<List<Issue>> GetAllForFacility(Guid userId, Guid facilityId);

    Task<Issue?> FindById(Guid userId, Guid issueId);

    Task<Issue> Create(Facility facility, User filer, DateTimeOffset occurredAt, string description,
        string location, string? remedialAction, IssuePriority priority, IssueCategory category);

    Task<List<Document>> GetAllDocuments(Guid userId, Guid issueId);

    Task<Document?> FindDocument(Guid userId, Guid issueId, Guid documentId);

    Task<Document> AddDocument(Issue issue, User user, DocumentType documentType,
        IUploadResult details);

    Task MarkAsValidated(Issue issue, User manager, string? notes);

    Task ScheduleRepair(Issue issue, User manager, string? notes, string? repairerName, string? repairerPhoneNumber,
        DateOnly? scheduledRepairDate, TimeOnly? scheduledRepairStartTime, TimeOnly? scheduledRepairEndTime,
        RepairCostsReq? costs = null, Contractor? contractor = null);

    Task MarkAsDuplicate(Issue issue, User manager, string? notes);

    Task MarkAsRepaired(Issue issue, User manager, string? notes, RepairCostsReq? costs = null);

    Task MarkAsResolved(Issue issue, User tenantUser);

    Task Reopen(Issue issue, User tenantUser, string reason);

    Task SetRepairCosts(Issue issue, RepairCostsReq req);

    Task ChangePriority(Issue issue, IssuePriority priority);

    Task<List<IssueLogEntry>> GetLogs(Guid userId, Guid issueId);

    Task<List<IssueComment>> GetComments(Guid userId, Guid issueId);

    Task<IssueComment> AddComment(Issue issue, User author, string body);
}
