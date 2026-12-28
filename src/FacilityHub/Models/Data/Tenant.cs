using System.ComponentModel.DataAnnotations;
using FacilityHub.Enums;

namespace FacilityHub.Models.Data;

public class Tenant : Entity
{
    [StringLength(512)]
    public string Name { get; private set; }

    [StringLength(256)]
    public string EmailAddress { get; private set; }

    [StringLength(256)]
    public string? PhoneNumber { get; private set; }

    public User? User { get; private set; }

    public List<Document> Documents { get; set; } = [];

    public List<TenancyHistory> History { get; private set; }

    public DateTimeOffset? EndedAt { get; private set; }

    public User CreatedBy { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

#pragma warning disable CS8618
    private Tenant() { }
#pragma warning restore CS8618

    public Tenant(User creator, string name, string emailAddress, string? phoneNumber, DateOnly periodStart,
        DateOnly periodEnd, DateOnly paidAt,
        User? user = null)
    {
        User = user;
        Name = name;
        PhoneNumber = phoneNumber;
        EmailAddress = emailAddress.Trim().ToLowerInvariant();
        History = [new(periodStart, periodEnd, paidAt)];

        CreatedBy = creator;
        CreatedAt = DateTimeOffset.Now;
    }

    public void SetUser(User user) => User = user;

    public TenancyHistory CurrentPeriod() => History.MaxBy(x => x.CreatedAt)!;

    public void Renew(DateOnly startsAt, DateOnly endsAt)
    {
        if (startsAt <= CurrentPeriod().PeriodEnd)
            throw new InvalidOperationException("The new period must start after the current period ends");

        History = [.. History, new TenancyHistory(startsAt, endsAt, null)];
    }

    public void SetRent(decimal amount, string currency, RentDuePattern duePattern) =>
        CurrentPeriod().SetRent(amount, currency, duePattern);

    public void RecordPayment(DateOnly paidAt, decimal amount) =>
        CurrentPeriod().RecordPayment(paidAt, amount);

    public void End() => EndedAt = DateTimeOffset.UtcNow;
}
