using FacilityHub.IntegrationTests.Infrastructure;
using FacilityHub.Models.Data;
using FacilityHub.Models.Email;
using FacilityHub.Services.Implementations;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace FacilityHub.IntegrationTests.Services;

public class LeaseExpiryReminderTests(ApiFixture api) : IntegrationTest(api)
{
    [Fact]
    public async Task EachReminderPointNotifiesTheManagerOwnerAndTenantOnlyOnceAcrossRuns()
    {
        var end = new DateOnly(2035, 12, 31);
        var scenario = await CreateLeaseAsync(end);

        await RunAsync(end.AddDays(-31));
        RemindersTo(scenario.Manager.EmailAddress).Must().BeEmpty();

        // Separate scopes share the database, just as two instances of the application would.
        await Task.WhenAll(RunAsync(end.AddDays(-30)), RunAsync(end.AddDays(-30)));
        await RunAsync(end.AddDays(-14));
        await RunAsync(end.AddDays(-14));
        await RunAsync(end.AddDays(-7));
        await RunAsync(end.AddDays(-7));
        await RunAsync(end);

        foreach (var user in new[] { scenario.Manager, scenario.Owner, scenario.Tenant })
        {
            var reminders = RemindersTo(user.EmailAddress);
            reminders.Must().HaveCount(3);
            reminders.Count(x => x.Content.Contains("in 30 days.")).Must().Be(1);
            reminders.Count(x => x.Content.Contains("in 14 days.")).Must().Be(1);
            reminders.Count(x => x.Content.Contains("in 7 days.")).Must().Be(1);
            reminders.All(x => x.Content.Contains($"/dashboard/facilities/{scenario.FacilityId:D}")).Must().BeTrue();
        }

        RemindersTo(scenario.Stranger.EmailAddress).Must().BeEmpty();
        var claims = await WithDatabase(db => db.LeaseExpiryReminders.CountAsync(x =>
            x.EmailAddress == scenario.Tenant.EmailAddress && x.PeriodEnd == end));
        claims.Must().Be(3);
    }

    [Fact]
    public async Task RenewalAndEndingStopRemindersForTheOldPeriod()
    {
        var end = new DateOnly(2036, 12, 31);
        var renewedEnd = end.AddYears(1);
        var scenario = await CreateLeaseAsync(end);
        await RunAsync(end.AddDays(-30));

        await WithDatabase(async db =>
        {
            var facility = await db.Facilities.Include(x => x.Tenant).SingleAsync(x => x.Id == scenario.FacilityId);
            facility.Tenant!.History.Add(new TenancyHistory(end.AddDays(1), renewedEnd, end));
            db.Entry(facility.Tenant).Property(x => x.History).IsModified = true;
            return await db.SaveChangesAsync();
        });

        await RunAsync(end.AddDays(-14));
        RemindersTo(scenario.Tenant.EmailAddress).Must().HaveCount(1);
        await RunAsync(renewedEnd.AddDays(-30));
        RemindersTo(scenario.Tenant.EmailAddress).Must().HaveCount(2);

        await WithDatabase(async db =>
        {
            var facility = await db.Facilities.Include(x => x.Tenant).SingleAsync(x => x.Id == scenario.FacilityId);
            db.Entry(facility).Reference(x => x.Tenant).CurrentValue = null;
            return await db.SaveChangesAsync();
        });

        await RunAsync(renewedEnd.AddDays(-14));
        RemindersTo(scenario.Tenant.EmailAddress).Must().HaveCount(2);
        RemindersTo(scenario.Manager.EmailAddress).Must().HaveCount(2);
    }

    [Fact]
    public async Task UnregisteredTenantsReceiveRemindersAndOneFailedDeliveryDoesNotStopOthers()
    {
        var end = new DateOnly(2038, 12, 31);
        var scenario = await CreateLeaseAsync(end, linkTenant: false);
        Api.Emails.ThrowOnSendTo(scenario.Manager.EmailAddress);

        await RunAsync(end.AddDays(-30));
        await RunAsync(end.AddDays(-30));

        RemindersTo(scenario.Manager.EmailAddress).Must().BeEmpty();
        RemindersTo(scenario.Owner.EmailAddress).Must().HaveCount(1);
        RemindersTo(scenario.Tenant.EmailAddress).Must().HaveCount(1);
        RemindersTo(scenario.Tenant.EmailAddress).Single().Content.Must().Contain("Hey Tara,");
    }

    private async Task<Scenario> CreateLeaseAsync(DateOnly end, bool linkTenant = true)
    {
        var manager = await RegisterAsync("Mary", "Manager");
        var owner = await RegisterAsync("Olu", "Owner");
        var tenant = linkTenant ? await RegisterAsync("Tara", "Tenant") : await RegisterDeletedUserAsync();
        var stranger = await RegisterAsync("Sam", "Stranger");
        var facilityId = await CreateFacilityAsync(manager);
        await AddOwnerAsync(manager, facilityId, owner);

        await WithDatabase(async db =>
        {
            var facility = await db.Facilities.SingleAsync(x => x.Id == facilityId);
            var managerUser = await db.Users.SingleAsync(x => x.Id == manager.Id);
            var tenantUser = linkTenant ? await db.Users.SingleAsync(x => x.Id == tenant.Id) : null;
            facility.SetTenant(managerUser, tenantUser, "Tara Tenant", tenant.EmailAddress, null,
                end.AddYears(-1).AddDays(1), end, end.AddYears(-1));
            return await db.SaveChangesAsync();
        });

        return new Scenario(facilityId, manager, owner, tenant, stranger);
    }

    private async Task RunAsync(DateOnly runDate)
    {
        await using var scope = Api.CreateScope();
        await scope.ServiceProvider.GetRequiredService<LeaseExpiryReminderService>().RunAsync(runDate);
    }

    private List<EmailMessage> RemindersTo(string address) => Api.Emails.SentTo(address)
        .Where(x => x.Subject.StartsWith("Lease expiry reminder for", StringComparison.Ordinal)).ToList();
}
