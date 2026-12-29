namespace FacilityHub.Models.Request;

public class RecordRentPaymentReq
{
    public DateOnly Date { get; set; }

    public decimal Amount { get; set; }
}
