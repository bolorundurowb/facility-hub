namespace FacilityHub.Models.Request;

public class ReadyToRepairReq : IssueStatusChangeReq
{
    public Guid? ContractorId { get; set; }

    public RepairCostsReq? RepairCosts { get; set; }
    public string? RepairerName { get; set; }

    public string? RepairerPhoneNumber { get; set; }

    public DateOnly? ScheduledRepairDate { get; set; }

    public TimeOnly? ScheduledRepairStartTime { get; set; }

    public TimeOnly? ScheduledRepairEndTime { get; set; }
}
