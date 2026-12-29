namespace FacilityHub.Models.Request;

public class RepairCostsReq
{
    public decimal? EstimatedCost { get; set; }
    public decimal? ActualCost { get; set; }
    public string? CostCurrency { get; set; }
    public Guid? InvoiceDocumentId { get; set; }
}
