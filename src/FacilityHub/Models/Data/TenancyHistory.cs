using System.Text.Json.Serialization;
using FacilityHub.Enums;

namespace FacilityHub.Models.Data;

public class TenancyHistory
{
    public DateOnly PeriodStart { get; private set; }

    public DateOnly PeriodEnd { get; private set; }

    public DateOnly? PaidAt { get; private set; }

    [JsonInclude]
    public DateTimeOffset CreatedAt { get; private set; }

    [JsonInclude]
    public decimal? RentAmount { get; private set; }

    [JsonInclude]
    public string? Currency { get; private set; }

    [JsonInclude]
    public RentDuePattern? DuePattern { get; private set; }

    [JsonInclude]
    public List<RentPayment> Payments { get; private set; } = [];

    public TenancyHistory(DateOnly periodStart, DateOnly periodEnd, DateOnly? paidAt)
    {
        PeriodStart = periodStart;
        PeriodEnd = periodEnd;
        PaidAt = paidAt;
        CreatedAt = DateTimeOffset.UtcNow;
    }

    public void SetRent(decimal amount, string currency, RentDuePattern duePattern)
    {
        currency = currency.ToUpperInvariant();
        if (Payments.Count > 0 && Currency != currency)
            throw new InvalidOperationException("The currency cannot be changed after recording payments");

        RentAmount = amount;
        Currency = currency;
        DuePattern = duePattern;
    }

    public void RecordPayment(DateOnly paidAt, decimal amount)
    {
        if (RentAmount == null)
            throw new InvalidOperationException("Set rent terms before recording payments");

        Payments.Add(new RentPayment(paidAt, amount));
    }
}
