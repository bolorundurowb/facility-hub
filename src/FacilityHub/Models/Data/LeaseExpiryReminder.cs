using System.ComponentModel.DataAnnotations;

namespace FacilityHub.Models.Data;

public class LeaseExpiryReminder
{
    public Guid TenantId { get; private set; }
    public DateOnly PeriodStart { get; private set; }
    public DateOnly PeriodEnd { get; private set; }
    public int DaysBeforeExpiry { get; private set; }

    [StringLength(256)]
    public string EmailAddress { get; private set; } = null!;

    public DateTimeOffset ClaimedAt { get; private set; }
}
