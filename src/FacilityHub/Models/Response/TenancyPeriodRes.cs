using FacilityHub.Enums;

namespace FacilityHub.Models.Response;

public class TenancyPeriodRes
{
    public DateOnly PeriodStart { get; set; }

    public DateOnly PeriodEnd { get; set; }

    public DateOnly? PaidAt { get; set; }

    public decimal? RentAmount { get; set; }

    public string? Currency { get; set; }

    public RentDuePattern? DuePattern { get; set; }

    public List<RentPaymentRes> Payments { get; set; } = [];
}

public record RentPaymentRes(DateOnly Date, decimal Amount);
