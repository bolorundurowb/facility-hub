using Coravel.Invocable;
using FacilityHub.DataContext;
using FacilityHub.Extensions;
using FacilityHub.Helpers;
using FacilityHub.Models.Data;
using FacilityHub.Models.Email;
using FacilityHub.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace FacilityHub.Services.Implementations;

public class LeaseExpiryReminderService(
    FacilityHubDbContext dbContext,
    IEmailService emailService,
    ILogger<LeaseExpiryReminderService> logger) : IInvocable
{
    public Task Invoke() => RunAsync(DateOnly.FromDateTime(DateTime.UtcNow));

    public async Task RunAsync(DateOnly runDate)
    {
        var facilities = await dbContext.Facilities
            .AsNoTracking()
            .AsSplitQuery()
            .Where(x => x.Tenant != null)
            .Include(x => x.Tenant)
            .ThenInclude(x => x!.User)
            .Include(x => x.Managers)
            .Include(x => x.Owners)
            .Include(x => x.Parent).ThenInclude(x => x!.Owners)
            .Include(x => x.Parent).ThenInclude(x => x!.Managers)
            .ToListAsync();

        foreach (var facility in facilities)
        {
            var tenant = facility.Tenant!;
            var period = tenant.History.MaxBy(x => x.CreatedAt);
            if (period is null)
                continue;

            var daysBeforeExpiry = period.PeriodEnd.DayNumber - runDate.DayNumber;
            if (daysBeforeExpiry is not (30 or 14 or 7))
                continue;

            foreach (var recipient in RecipientsFor(facility, tenant))
                await SendReminderAsync(facility, tenant, period, daysBeforeExpiry, recipient);
        }
    }

    private async Task SendReminderAsync(Facility facility, Tenant tenant, TenancyHistory period,
        int daysBeforeExpiry, ReminderRecipient recipient)
    {
        try
        {
            var email = await EmailTemplateHelpers.GetLeaseExpiryReminderEmailAsync(recipient.FirstName,
                facility.Name, period.PeriodEnd, daysBeforeExpiry, facility.Id);

            // Claim each delivery in the database before contacting the email provider so a restart or
            // another application instance cannot repeat an email whose delivery outcome is uncertain.
            var claimed = await dbContext.Database.ExecuteSqlInterpolatedAsync($"""
                INSERT INTO "LeaseExpiryReminders"
                    ("TenantId", "PeriodStart", "PeriodEnd", "DaysBeforeExpiry", "EmailAddress", "ClaimedAt")
                VALUES ({tenant.Id}, {period.PeriodStart}, {period.PeriodEnd}, {daysBeforeExpiry},
                    {recipient.EmailAddress}, {DateTimeOffset.UtcNow})
                ON CONFLICT DO NOTHING
                """);
            if (claimed == 0)
                return;

            var sent = await emailService.SendAsync(new EmailRecipient(recipient.EmailAddress, recipient.Name), email);
            if (!sent)
                logger.LogWarning("Could not send the {Days}-day lease expiry reminder for facility {FacilityId} to '{Email}'",
                    daysBeforeExpiry, facility.Id, recipient.EmailAddress);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error sending the {Days}-day lease expiry reminder for facility {FacilityId} to '{Email}'",
                daysBeforeExpiry, facility.Id, recipient.EmailAddress);
        }
    }

    private static IEnumerable<ReminderRecipient> RecipientsFor(Facility facility, Tenant tenant)
    {
        var recipients = facility.EffectiveManagers().Concat(facility.EffectiveOwners())
            .Select(user => new ReminderRecipient(user.EmailAddress, user.FullName(), user.FirstName))
            .Append(new ReminderRecipient(tenant.User?.EmailAddress ?? tenant.EmailAddress,
                tenant.User?.FullName() ?? tenant.Name, tenant.User?.FirstName ?? tenant.Name.SplitName().FirstName));

        return recipients
            .Where(x => !string.IsNullOrWhiteSpace(x.EmailAddress))
            .Select(x => x with { EmailAddress = x.EmailAddress.Trim().ToLowerInvariant() })
            .DistinctBy(x => x.EmailAddress);
    }

    private sealed record ReminderRecipient(string EmailAddress, string? Name, string? FirstName);
}
