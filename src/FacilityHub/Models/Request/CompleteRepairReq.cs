namespace FacilityHub.Models.Request;

public class CompleteRepairReq : IssueStatusChangeReq
{
    public RepairCostsReq? RepairCosts { get; set; }
}
