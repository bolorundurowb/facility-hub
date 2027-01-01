using FacilityHub.Enums;
using FacilityHub.Models.Data;

namespace FacilityHub.Models.Response;

public class IssueRes
{
    public Guid Id { get; set; }

    public Guid? MaintenanceScheduleId { get; set; }
    public DateOnly? MaintenanceDueDate { get; set; }

    public Guid? FacilityId { get; set; }

    public string? FacilityName { get; set; }

    public string Code { get; set; } = null!;

    public DateTimeOffset OccurredAt { get; set; }

    public string Description { get; set; } = null!;

    public string Location { get; set; } = null!;

    public string? RemedialAction { get; set; }

    public IssueStatus Status { get; set; }

    public IssuePriority Priority { get; set; }

    public IssueCategory Category { get; set; }

    public Guid? FilerUserId { get; set; }

    public Guid? FilerTenantId { get; set; }

    public string? FilerName { get; set; }

    public DateTimeOffset FiledAt { get; set; }

    public ContactInformation? Repairer { get; set; }

    public DateOnly? ScheduledRepairDate { get; set; }

    public TimeOnly? ScheduledRepairStartTime { get; set; }

    public TimeOnly? ScheduledRepairEndTime { get; set; }

    public decimal? EstimatedCost { get; set; }

    public decimal? ActualCost { get; set; }

    public string? CostCurrency { get; set; }

    public Guid? InvoiceDocumentId { get; set; }

    public bool IsBuildingWide { get; set; }
    public bool CanViewFacility { get; set; }
    public bool CanContribute { get; set; }

    public bool CanClose { get; set; }

    public bool CanManage { get; set; }
}
