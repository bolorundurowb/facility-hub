using FacilityHub.Enums;

namespace FacilityHub.Models.Request;

public class SetRentReq
{
    public decimal Amount { get; set; }

    public string Currency { get; set; } = null!;

    public RentDuePattern DuePattern { get; set; }
}
