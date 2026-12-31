using System.ComponentModel.DataAnnotations;
using FacilityHub.Enums;
using shortid;

namespace FacilityHub.Models.Data;

public class Issue : Entity
{
    private static readonly ShortIdOptions
        GenOptions = new(useNumbers: true, useSpecialCharacters: false, length: 8);

    public Facility Facility { get; private set; }
    public Guid? MaintenanceScheduleId { get; private set; }
    public MaintenanceSchedule? MaintenanceSchedule { get; private set; }
    public DateOnly? MaintenanceDueDate { get; private set; }

    [StringLength(8)]
    public string Code { get; private set; }

    public DateTimeOffset OccurredAt { get; private set; }

    [StringLength(4096)]
    public string Description { get; private set; }

    [StringLength(256)]
    public string Location { get; private set; }

    [StringLength(512)]
    public string? RemedialAction { get; private set; }

    public IssueStatus Status { get; private set; }

    public IssuePriority Priority { get; private set; }

    public IssueCategory Category { get; private set; }

    public decimal? EstimatedCost { get; private set; }

    public decimal? ActualCost { get; private set; }

    public string? CostCurrency { get; private set; }

    public Guid? InvoiceDocumentId { get; private set; }

    public List<Document> Documents { get; set; } = [];

    public List<IssueLogEntry> Log { get; private set; } = [];

    public List<IssueComment> Comments { get; private set; } = [];

    public Tenant? FiledBy { get; private set; }

    public User? Filer { get; private set; }

    public DateTimeOffset FiledAt { get; private set; }

    public ContactInformation? Repairer { get; private set; }

    public DateOnly? ScheduledRepairDate { get; private set; }

    public TimeOnly? ScheduledRepairStartTime { get; private set; }

    public TimeOnly? ScheduledRepairEndTime { get; private set; }

#pragma warning disable CS8618
    private Issue() { }
#pragma warning restore CS8618

    public Issue(Facility facility, User? filer, DateTimeOffset occurredAt, string description, string location,
        string? remedialAction, IssuePriority priority, IssueCategory category)
    {
        Facility = facility;
        OccurredAt = occurredAt;
        Description = description;
        Location = location;
        RemedialAction = remedialAction;
        Priority = priority;
        Category = category;
        FiledBy = facility.Tenant;
        Filer = filer;

        Status = IssueStatus.Filed;
        FiledAt = DateTimeOffset.Now;
        Documents = [];
        Comments = [];
        Code = ShortId.Generate(GenOptions);
        Log = [new(null, Status, null)];
    }

    public static Issue ForMaintenance(MaintenanceSchedule schedule) =>
        new(schedule.Facility, null,
            new DateTimeOffset(schedule.NextDueDate.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero),
            schedule.TaskName, schedule.Facility.Name, null, schedule.Priority, schedule.Category)
        {
            FiledBy = null,
            MaintenanceSchedule = schedule,
            MaintenanceScheduleId = schedule.Id,
            MaintenanceDueDate = schedule.NextDueDate
        };

    public void AddDocument(Document document) => Documents.Add(document);

    public IssueComment AddComment(User author, string body)
    {
        var comment = new IssueComment(this, author, body);
        Comments.Add(comment);
        return comment;
    }

    public void SetRepairCosts(decimal? estimatedCost, decimal? actualCost, string? currency, Guid? invoiceDocumentId)
    {
        if (estimatedCost < 0 || actualCost < 0)
            throw new ArgumentOutOfRangeException(nameof(estimatedCost), "Repair costs cannot be negative");

        EstimatedCost = estimatedCost;
        ActualCost = actualCost;
        CostCurrency = currency?.ToUpperInvariant();
        InvoiceDocumentId = invoiceDocumentId;
    }

    public void ChangePriority(IssuePriority priority) => Priority = priority;

    public bool CanValidate() => Status is IssueStatus.Filed;

    public void Validate(User manager, string? notes)
    {
        if (!CanValidate())
            throw new InvalidOperationException("Only freshly filed issues can be validated");

        TransitionToStatus(manager, IssueStatus.Validated, notes);
    }

    public bool CanScheduleRepair() => Status is IssueStatus.Validated;

    public void ScheduleRepair(User manager, string? notes, string? repairerName, string? repairerPhoneNumber,
        DateOnly? scheduledRepairDate = null, TimeOnly? scheduledRepairStartTime = null,
        TimeOnly? scheduledRepairEndTime = null, Contractor? contractor = null)
    {
        if (!CanScheduleRepair())
            throw new InvalidOperationException("Only validated issues can be scheduled for repair");

        TransitionToStatus(manager, IssueStatus.RepairScheduled, notes);
        Repairer = contractor == null
            ? new ContactInformation(repairerName, repairerPhoneNumber)
            : new ContactInformation(contractor.Name, contractor.PhoneNumber, contractor.Id, contractor.EmailAddress, contractor.Trade);
        ScheduledRepairDate = scheduledRepairDate;
        ScheduledRepairStartTime = scheduledRepairStartTime;
        ScheduledRepairEndTime = scheduledRepairEndTime;
    }

    public bool CanMarkAsDuplicate() => Status is IssueStatus.Filed;

    public void MarkAsDuplicate(User manager, string? notes)
    {
        if (!CanMarkAsDuplicate())
            throw new InvalidOperationException("Only freshly filed issues can be marked as duplicate");

        TransitionToStatus(manager, IssueStatus.Duplicate, notes);
        AdvanceMaintenance();
    }

    public bool CanMarkAsRepaired() => Status is IssueStatus.RepairScheduled;

    public void MarkRepaired(User manager, string? notes) =>
        TransitionToStatus(manager, IssueStatus.Repaired, notes);

    public bool CanClose(User user) =>
        Status is IssueStatus.Repaired
        && (user.Id == FiledBy?.User?.Id
            // A vacant facility or planned maintenance issue has no reporting tenant to confirm the repair.
            || (FiledBy is null && IsOwnerOrManager(user)));

    public void Close(User user)
    {
        TransitionToStatus(user, IssueStatus.Closed, null);
        AdvanceMaintenance();
    }

    private void AdvanceMaintenance()
    {
        if (MaintenanceDueDate is { } due)
            MaintenanceSchedule?.Advance(due);
    }

    public bool CanReopen(User tenantUser) => Status is IssueStatus.Repaired && tenantUser.Id == FiledBy?.User?.Id;

    public void Reopen(User tenantUser, string reason) =>
        TransitionToStatus(tenantUser, IssueStatus.Filed, reason);

    #region Private Helpers

    private bool IsOwnerOrManager(User user) =>
        Facility.Owners?.Any(x => x.Id == user.Id) == true
        || Facility.Managers?.Any(x => x.Id == user.Id) == true;

    private void TransitionToStatus(User manager, IssueStatus transitionTo, string? notes)
    {
        var previousStatus = Status;
        Status = transitionTo;

        var entry = new IssueLogEntry(previousStatus, Status,
            $"Transitioned By: {manager.FullName()}\n{notes}");
        // Assign a new list so that Entity Framework saves later entries after the issue is loaded.
        Log = [.. Log ?? [], entry];
    }

    #endregion
}
