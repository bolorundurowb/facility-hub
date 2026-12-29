namespace FacilityHub.Models.Request;

public class RenewTenancyReq
{
    public DateOnly StartsAt { get; set; }

    public DateOnly EndsAt { get; set; }
}
