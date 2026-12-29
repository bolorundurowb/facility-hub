using System.Text.Json;
using FacilityHub.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace FacilityHub.IntegrationTests.Endpoints;

public class TenancyTests(ApiFixture api) : IntegrationTest(api)
{
    private static readonly object Renewal = new
    {
        startsAt = new DateOnly(2025, 1, 1),
        endsAt = new DateOnly(2025, 12, 31)
    };

    private static readonly object Rent = new
    {
        amount = 120_000m,
        currency = "ngn",
        duePattern = "Monthly"
    };

    private static readonly object Payment = new
    {
        date = new DateOnly(2025, 1, 1),
        amount = 20_000m
    };

    [Theory]
    [InlineData("manager")]
    [InlineData("owner")]
    public async Task ManagerAndOwnerCanRenewAndRecordRentPayments(string role)
    {
        var scenario = await CreateScenarioAsync();
        var path = $"/api/facilities/{scenario.FacilityId}";
        var user = scenario[role];
        var initial = await user.GetAsync(path).JsonAsync(200);
        var tenantId = initial.GetProperty("tenant").Id();

        await user.PostAsync($"{path}/tenancy/renew", Renewal).StatusAsync(200);
        await user.PutAsync($"{path}/tenancy/rent", Rent).StatusAsync(200);
        await user.PostAsync($"{path}/tenancy/payments", Payment).StatusAsync(200);
        await user.PostAsync($"{path}/tenancy/payments",
            new { date = new DateOnly(2025, 2, 1), amount = 30_000m }).StatusAsync(200);

        var loaded = (await user.GetAsync(path).JsonAsync(200)).GetProperty("tenant");
        loaded.Id().Must().Be(tenantId);
        loaded.Text("startsAt").Must().Be("2025-01-01");
        loaded.Text("endsAt").Must().Be("2025-12-31");

        var periods = loaded.GetProperty("periods");
        periods.GetArrayLength().Must().Be(2);
        periods[1].Text("periodStart").Must().Be("2024-01-01");
        periods[1].Text("paidAt").Must().Be("2023-12-20");
        periods[0].GetProperty("rentAmount").GetDecimal().Must().Be(120_000m);
        periods[0].Text("currency").Must().Be("NGN");
        periods[0].Text("duePattern").Must().Be("Monthly");
        var payments = periods[0].GetProperty("payments");
        payments.GetArrayLength().Must().Be(2);
        payments[0].GetProperty("amount").GetDecimal().Must().Be(20_000m);
        payments[1].GetProperty("amount").GetDecimal().Must().Be(30_000m);
        payments[1].Text("date").Must().Be("2025-02-01");

        var asTenant = (await scenario.Tenant.GetAsync(path).JsonAsync(200)).GetProperty("tenant");
        asTenant.Text("startsAt").Must().Be("2025-01-01");
        asTenant.GetProperty("periods").ValueKind.Must().Be(JsonValueKind.Null);
    }

    [Theory]
    [InlineData("tenant", 403)]
    [InlineData("stranger", 404)]
    public async Task TenantAndStrangerCannotManageTheTenancy(string role, int status)
    {
        var scenario = await CreateScenarioAsync();
        var path = $"/api/facilities/{scenario.FacilityId}/tenancy";
        var user = scenario[role];

        await user.PostAsync($"{path}/renew", Renewal).StatusAsync(status);
        await user.PutAsync($"{path}/rent", Rent).StatusAsync(status);
        await user.PostAsync($"{path}/payments", Payment).StatusAsync(status);
        await user.DeleteAsync(path).StatusAsync(status);
    }

    [Theory]
    [InlineData("manager")]
    [InlineData("owner")]
    public async Task EndingATenancyPreservesPeriodsAndTheFormerTenantsIssues(string role)
    {
        var scenario = await CreateScenarioAsync();
        var path = $"/api/facilities/{scenario.FacilityId}";
        var issueId = await ReportIssueAsync(scenario.Tenant, scenario.FacilityId);
        var original = (await scenario.Manager.GetAsync(path).JsonAsync(200)).GetProperty("tenant");
        await scenario.Manager.PutAsync($"{path}/tenancy/rent", Rent).StatusAsync(200);
        await scenario.Manager.PostAsync($"{path}/tenancy/payments", Payment).StatusAsync(200);

        await scenario[role].DeleteAsync($"{path}/tenancy").StatusAsync(200);

        var ended = await scenario.Manager.GetAsync(path).JsonAsync(200);
        ended.GetProperty("tenant").ValueKind.Must().Be(JsonValueKind.Null);
        var previous = ended.GetProperty("previousTenancies")[0];
        previous.Id().Must().Be(original.Id());
        previous.GetProperty("endedAt").ValueKind.Must().Be(JsonValueKind.String);
        previous.GetProperty("periods")[0].GetProperty("payments").GetArrayLength().Must().Be(1);

        (await scenario.Tenant.GetAsync("/api/facilities").JsonAsync(200)).ItemIds().Must().BeEmpty();
        await scenario.Tenant.GetAsync(path).StatusAsync(404);
        await scenario.Tenant.GetAsync($"/api/issues/{issueId}").StatusAsync(200);
        await scenario.Tenant.PostAsync("/api/issues/report", IssueRequest(scenario.FacilityId)).StatusAsync(403);

        await SetTenantAsync(scenario.Manager, scenario.FacilityId, scenario.Stranger.EmailAddress);
        var replacement = await scenario.Manager.GetAsync(path).JsonAsync(200);
        replacement.GetProperty("previousTenancies")[0].Id().Must().Be(original.Id());
        (await scenario.Stranger.GetAsync(path).JsonAsync(200))
            .GetProperty("previousTenancies").ValueKind.Must().Be(JsonValueKind.Null);
    }

    [Fact]
    public async Task EndingATenancyExpiresItsOutstandingInvitations()
    {
        var manager = await RegisterAsync();
        var facilityId = await CreateFacilityAsync(manager);
        var emailAddress = NewEmailAddress();
        await SetTenantAsync(manager, facilityId, emailAddress);
        var invitation = await FindInvitationAsync(facilityId, emailAddress);
        var path = $"/api/facilities/{facilityId}";

        await manager.DeleteAsync($"{path}/tenancy").StatusAsync(200);

        var stored = await WithDatabase(db => db.FacilityInvitations.SingleAsync(x => x.Id == invitation.Id));
        stored.IsExpired().Must().BeTrue();
        var formerTenant = await RegisterAsync(emailAddress: emailAddress);
        await ClaimAsync(formerTenant, invitation).StatusAsync(400);
        await formerTenant.GetAsync(path).StatusAsync(404);
    }

    [Fact]
    public async Task TenancyChangesValidateInputsAndPreventOverlappingRenewals()
    {
        var scenario = await CreateScenarioAsync();
        var path = $"/api/facilities/{scenario.FacilityId}/tenancy";
        var user = scenario.Manager;

        await user.PostAsync($"{path}/renew", new
        {
            startsAt = new DateOnly(2024, 6, 1),
            endsAt = new DateOnly(2025, 6, 1)
        }).StatusAsync(400);
        await user.PostAsync($"{path}/payments", Payment).StatusAsync(400);
        await user.PutAsync($"{path}/rent", new { amount = -1, currency = "N", duePattern = "Monthly" })
            .StatusAsync(412);
        await user.PostAsync($"{path}/payments", new { date = DateOnly.MaxValue, amount = 0 }).StatusAsync(412);
        await user.PostAsync($"{path}/renew", Renewal).StatusAsync(200);
        await user.PostAsync($"{path}/renew", Renewal).StatusAsync(400);
        await user.PutAsync($"{path}/rent", Rent).StatusAsync(200);
        await user.PostAsync($"{path}/payments", Payment).StatusAsync(200);
        await user.PutAsync($"{path}/rent", new { amount = 12_000m, currency = "USD", duePattern = "Upfront" })
            .StatusAsync(400);
    }
}
