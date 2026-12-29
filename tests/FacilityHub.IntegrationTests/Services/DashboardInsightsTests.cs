using System.Text.Json;
using FacilityHub.Enums;
using FacilityHub.IntegrationTests.Infrastructure;
using FacilityHub.Models.Data;
using FacilityHub.Models.DTOs;
using FacilityHub.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace FacilityHub.IntegrationTests.Services;

public class DashboardInsightsTests(ApiFixture api) : IntegrationTest(api)
{
    private static readonly DateTimeOffset AsOf = new(2025, 2, 1, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task LeaseExpiriesIncludeTodayAndDaySixtyAndExcludeUnrelatedFacilities()
    {
        var scenario = await CreateScenarioAsync();
        var today = DateOnly.FromDateTime(AsOf.UtcDateTime);
        await RenewAsync(scenario, new DateOnly(2025, 1, 1), today);
        var otherFacility = await CreateExpiringTenancyAsync(scenario.Manager, today.AddDays(60));
        await CreateExpiringTenancyAsync(scenario.Manager, today.AddDays(61));
        await CreateExpiringTenancyAsync(scenario.Manager, today.AddDays(-1));
        await CreateExpiringTenancyAsync(scenario.Stranger, today.AddDays(2));

        // The archived facility and the ended tenancy would otherwise fall inside the window.
        var archived = await CreateExpiringTenancyAsync(scenario.Manager, today.AddDays(10));
        await AddOwnerAsync(scenario.Manager, archived, scenario.Owner);
        await scenario.Owner.PostAsync($"/api/facilities/{archived}/archive").StatusAsync(200);
        var ended = await CreateExpiringTenancyAsync(scenario.Manager, today.AddDays(15));
        await scenario.Manager.DeleteAsync($"/api/facilities/{ended}/tenancy").StatusAsync(200);

        var manager = await InsightsAsync(scenario.Manager);
        manager.LeaseExpiryWindowDays.Must().Be(60);
        manager.UpcomingLeaseExpiries.Select(x => (x.FacilityId, x.DaysUntilExpiry))
            .Must().BeSequenceEqual([(scenario.FacilityId, 0), (otherFacility, 60)]);
        manager.UpcomingLeaseExpiries[0].FacilityName.Must().Be("Palm Court");
        manager.UpcomingLeaseExpiries[0].TenantName.Must().Be("Grace Hopper");

        foreach (var user in new[] { scenario.Owner, scenario.Tenant })
            (await InsightsAsync(user)).UpcomingLeaseExpiries.Select(x => x.FacilityId)
                .Must().BeSequenceEqual([scenario.FacilityId]);

        (await InsightsAsync(scenario.Stranger)).UpcomingLeaseExpiries.Any(x => x.FacilityId == scenario.FacilityId)
            .Must().BeFalse();

        await RenewAsync(scenario, today.AddDays(1), today.AddDays(120));
        (await InsightsAsync(scenario.Owner)).UpcomingLeaseExpiries.Must().BeEmpty();
    }

    [Fact]
    public async Task OpenIssuesAreGroupedAndOverdueAfterSevenFullDaysInFiledOrValidatedStatus()
    {
        var scenario = await CreateScenarioAsync();
        var overdueFiled = await CreateIssueAsync(scenario, IssueStatus.Filed, AsOf.AddDays(-7), AsOf.AddDays(-7));
        var recentFiled = await CreateIssueAsync(scenario, IssueStatus.Filed, AsOf.AddDays(-7).AddMinutes(1),
            AsOf.AddDays(-7).AddMinutes(1));
        var overdueValidated = await CreateIssueAsync(scenario, IssueStatus.Validated, AsOf.AddDays(-20),
            AsOf.AddDays(-7));
        var recentValidated = await CreateIssueAsync(scenario, IssueStatus.Validated, AsOf.AddDays(-20),
            AsOf.AddDays(-1));
        var scheduled = await CreateIssueAsync(scenario, IssueStatus.RepairScheduled, AsOf.AddDays(-20),
            AsOf.AddDays(-10));
        var repaired = await CreateIssueAsync(scenario, IssueStatus.Repaired, AsOf.AddDays(-20), AsOf.AddDays(-10));
        var duplicate = await CreateIssueAsync(scenario, IssueStatus.Duplicate, AsOf.AddDays(-20), AsOf.AddDays(-10));

        // Reopening starts a new Filed status age even though the issue has been open much longer.
        var reopened = await CreateIssueAsync(scenario, IssueStatus.Repaired, AsOf.AddDays(-20), AsOf.AddDays(-10));
        await scenario.Tenant.PatchAsync($"/api/issues/{reopened}/reopen", new { reason = "Still leaking" })
            .StatusAsync(200);
        await SetIssueTimesAsync(reopened, AsOf.AddDays(-20), AsOf.AddDays(-1));

        var insights = await InsightsAsync(scenario.Manager);
        insights.OverdueThresholdDays.Must().Be(7);
        insights.OpenIssuesByStatus.Select(x => x.Status).Must().BeSequenceEqual(
            [IssueStatus.Filed, IssueStatus.Validated, IssueStatus.RepairScheduled, IssueStatus.Repaired]);

        var open = insights.OpenIssuesByStatus.SelectMany(x => x.Issues).ToDictionary(x => x.IssueId);
        open.Count.Must().Be(7);
        open[overdueFiled].IsOverdue.Must().BeTrue();
        open[recentFiled].IsOverdue.Must().BeFalse();
        open[overdueValidated].IsOverdue.Must().BeTrue();
        open[recentValidated].IsOverdue.Must().BeFalse();
        open[recentValidated].AgeDays.Must().Be(20);
        open[recentValidated].DaysInStatus.Must().Be(1);
        open[reopened].IsOverdue.Must().BeFalse();
        open[reopened].DaysInStatus.Must().Be(1);
        open[scheduled].IsOverdue.Must().BeFalse();
        open[repaired].IsOverdue.Must().BeFalse();
        open.ContainsKey(duplicate).Must().BeFalse();
        insights.OpenIssuesByStatus.Single(x => x.Status == IssueStatus.Repaired).Issues.Single().IssueId
            .Must().Be(repaired);
    }

    [Fact]
    public async Task ResolutionAverageUsesTheClosureDateAndIncludesOnlyIssuesClosedInTheLastNinetyDays()
    {
        var scenario = await CreateScenarioAsync();
        // An issue filed over 90 days ago still counts if it was closed inside the window.
        await CreateIssueAsync(scenario, IssueStatus.Closed, AsOf.AddDays(-96), AsOf.AddDays(-90));
        await CreateIssueAsync(scenario, IssueStatus.Closed, AsOf.AddDays(-3), AsOf.AddDays(-1));
        await CreateIssueAsync(scenario, IssueStatus.Closed, AsOf.AddDays(-110), AsOf.AddDays(-91));
        await CreateIssueAsync(scenario, IssueStatus.Duplicate, AsOf.AddDays(-20), AsOf.AddDays(-1));
        await CreateIssueAsync(scenario, IssueStatus.Repaired, AsOf.AddDays(-2), AsOf.AddDays(-1));

        foreach (var user in new[] { scenario.Owner, scenario.Manager, scenario.Tenant })
        {
            var insights = await InsightsAsync(user);
            insights.ResolutionWindowDays.Must().Be(90);
            insights.ClosedIssueCount.Must().Be(2);
            insights.AverageResolutionDays.Must().Be(4d);
        }

        var stranger = await InsightsAsync(scenario.Stranger);
        stranger.ClosedIssueCount.Must().Be(0);
        stranger.AverageResolutionDays.VerifyNullable().BeNull();
    }

    [Fact]
    public async Task NewTenantDoesNotSeePreviousTenantsIssuesAndFormerTenantLosesDashboardFacilityAccess()
    {
        var scenario = await CreateScenarioAsync();
        var oldIssue = await ReportIssueAsync(scenario.Tenant, scenario.FacilityId);
        var newTenant = await RegisterAsync();
        await SetTenantAsync(scenario.Manager, scenario.FacilityId, newTenant.EmailAddress);
        var newIssue = await ReportIssueAsync(scenario.Manager, scenario.FacilityId);

        foreach (var user in new[] { scenario.Manager, scenario.Owner })
            (await InsightsAsync(user)).OpenIssuesByStatus.SelectMany(x => x.Issues).Select(x => x.IssueId)
                .Order().Must().BeSequenceEqual(new[] { oldIssue, newIssue }.Order());

        (await InsightsAsync(newTenant)).OpenIssuesByStatus.SelectMany(x => x.Issues).Select(x => x.IssueId)
            .Must().BeSequenceEqual([newIssue]);
        (await InsightsAsync(scenario.Tenant)).OpenIssuesByStatus.SelectMany(x => x.Issues).Must().BeEmpty();
        (await InsightsAsync(scenario.Stranger)).OpenIssuesByStatus.SelectMany(x => x.Issues).Must().BeEmpty();
        await scenario.Tenant.GetAsync($"/api/issues/{oldIssue}").StatusAsync(200);
    }

    [Fact]
    public async Task InsightsEndpointReturnsScopedDataAndEmptyStates()
    {
        var scenario = await CreateScenarioAsync();
        var issueId = await ReportIssueAsync(scenario.Tenant, scenario.FacilityId);
        var manager = await scenario.Manager.GetAsync("/api/statistics/insights").JsonAsync(200);
        var row = manager.GetProperty("openIssuesByStatus")[0].GetProperty("issues")[0];
        row.GetProperty("issueId").GetGuid().Must().Be(issueId);

        var stranger = await scenario.Stranger.GetAsync("/api/statistics/insights").JsonAsync(200);
        stranger.GetProperty("upcomingLeaseExpiries").GetArrayLength().Must().Be(0);
        foreach (var group in stranger.GetProperty("openIssuesByStatus").EnumerateArray())
            group.GetProperty("issues").GetArrayLength().Must().Be(0);
        stranger.GetProperty("averageResolutionDays").ValueKind.Must().Be(JsonValueKind.Null);
    }

    private Task<DashboardInsightsDto> InsightsAsync(ApiUser user) =>
        WithService((IStatisticService x) => x.GetInsights(user.Id, AsOf));

    private static Task RenewAsync(Scenario scenario, DateOnly start, DateOnly expiry) =>
        scenario.Manager.PostAsync($"/api/facilities/{scenario.FacilityId}/tenancy/renew", new
        {
            startsAt = start, endsAt = expiry
        }).StatusAsync(200);

    private static async Task<Guid> CreateExpiringTenancyAsync(ApiUser manager, DateOnly expiry)
    {
        var facility = await CreateFacilityAsync(manager);
        await manager.PostAsync("/api/invitations/tenant", new
        {
            facilityId = facility, name = "Example Tenant", emailAddress = NewEmailAddress(),
            startsAt = expiry.AddYears(-1), endsAt = expiry, paidAt = expiry.AddYears(-1)
        }).StatusAsync(201);
        return facility;
    }

    private async Task<Guid> CreateIssueAsync(Scenario scenario, IssueStatus status, DateTimeOffset filedAt,
        DateTimeOffset statusSince)
    {
        var issueId = await ReportIssueAsync(scenario.Tenant, scenario.FacilityId);
        var path = $"/api/issues/{issueId}";
        if (status == IssueStatus.Duplicate)
            await scenario.Manager.PatchAsync($"{path}/mark-as-duplicate", new { }).StatusAsync(200);
        else
        {
            if (status >= IssueStatus.Validated)
                await scenario.Manager.PatchAsync($"{path}/validate", new { }).StatusAsync(200);
            if (status >= IssueStatus.RepairScheduled)
                await scenario.Manager.PatchAsync($"{path}/schedule-repair", new { }).StatusAsync(200);
            if (status >= IssueStatus.Repaired)
                await scenario.Manager.PatchAsync($"{path}/mark-as-repaired", new { }).StatusAsync(200);
            if (status == IssueStatus.Closed)
                await scenario.Tenant.PatchAsync($"{path}/close").StatusAsync(200);
        }

        await SetIssueTimesAsync(issueId, filedAt, statusSince);
        return issueId;
    }

    private Task<int> SetIssueTimesAsync(Guid issueId, DateTimeOffset filedAt, DateTimeOffset statusSince) =>
        WithDatabase(async db =>
        {
            var issue = await db.Issues.SingleAsync(x => x.Id == issueId);
            db.Entry(issue).Property(x => x.FiledAt).CurrentValue = filedAt;
            var datedLog = issue.Log.Select((entry, index) => new
            {
                entry.TransitionedFrom, entry.TransitionedTo, entry.Notes,
                LoggedAt = index == issue.Log.Count - 1 ? statusSince : filedAt
            });
            db.Entry(issue).Property(x => x.Log).CurrentValue =
                JsonSerializer.Deserialize<List<IssueLogEntry>>(JsonSerializer.Serialize(datedLog))!;
            return await db.SaveChangesAsync();
        });
}
