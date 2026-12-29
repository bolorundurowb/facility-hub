using System.Text.Json;
using FacilityHub.IntegrationTests.Infrastructure;

namespace FacilityHub.IntegrationTests.Endpoints;

public class PortfolioMapTests(ApiFixture api) : IntegrationTest(api)
{
    [Fact]
    public async Task PortfolioListsAllActiveFacilitiesVisibleToTheCallerWithLocationsAndPermissions()
    {
        var scenario = await CreateScenarioAsync();
        await scenario.Manager.PutAsync($"/api/facilities/{scenario.FacilityId}", new
        {
            name = "Palm Court", address = "1 Marina Road", location = new { longitude = 5.5, latitude = 7.2 }
        }).StatusAsync(200);

        var unlocatedId = await CreateFacilityAsync(scenario.Manager, "Annex");
        var archivedId = await CreateFacilityAsync(scenario.Manager, "Archive");
        await AddOwnerAsync(scenario.Manager, archivedId, scenario.Owner);
        await scenario.Owner.PostAsync($"/api/facilities/{archivedId}/archive").StatusAsync(200);
        await CreateFacilityAsync(scenario.Stranger, "Unrelated");

        var manager = await scenario.Manager.GetAsync("/api/facilities/portfolio").JsonAsync(200);
        var owner = await scenario.Owner.GetAsync("/api/facilities/portfolio").JsonAsync(200);
        var tenant = await scenario.Tenant.GetAsync("/api/facilities/portfolio").JsonAsync(200);

        manager.Ids().Must().BeSequenceEqual([unlocatedId, scenario.FacilityId]);
        owner.Ids().Must().BeSequenceEqual([scenario.FacilityId]);
        tenant.Ids().Must().BeSequenceEqual([scenario.FacilityId]);
        (await scenario.Stranger.GetAsync("/api/facilities/portfolio").JsonAsync(200)).Ids()
            .Must().NotContain(scenario.FacilityId);

        manager[0].GetProperty("location").ValueKind.Must().Be(JsonValueKind.Null);
        manager[0].GetProperty("openIssueCount").GetInt32().Must().Be(0);
        manager[0].GetProperty("canEditLocation").GetBoolean().Must().BeTrue();
        var location = manager[1].GetProperty("location");
        location.GetProperty("longitude").GetDouble().Must().Be(5.5);
        location.GetProperty("latitude").GetDouble().Must().Be(7.2);
        owner[0].GetProperty("canEditLocation").GetBoolean().Must().BeTrue();
        tenant[0].GetProperty("canEditLocation").GetBoolean().Must().BeFalse();

        await Api.CreateClient().GetAsync("/api/facilities/portfolio").StatusAsync(401);
    }

    [Fact]
    public async Task PortfolioOpenIssueCountsMatchIssuesVisibleToEachRole()
    {
        var scenario = await CreateScenarioAsync();
        await ReportIssueAsync(scenario.Tenant, scenario.FacilityId);

        var duplicate = await ReportIssueAsync(scenario.Tenant, scenario.FacilityId);
        await scenario.Manager.PatchAsync($"/api/issues/{duplicate}/mark-as-duplicate", new { }).StatusAsync(200);

        var closed = await ReportIssueAsync(scenario.Tenant, scenario.FacilityId);
        await RepairIssue(scenario.Manager, closed);
        await scenario.Tenant.PatchAsync($"/api/issues/{closed}/close").StatusAsync(200);

        var repaired = await ReportIssueAsync(scenario.Tenant, scenario.FacilityId);
        await RepairIssue(scenario.Manager, repaired);

        await AssertCount(scenario.Manager, scenario.FacilityId, 2);
        await AssertCount(scenario.Owner, scenario.FacilityId, 2);
        await AssertCount(scenario.Tenant, scenario.FacilityId, 2);

        var newTenant = await RegisterAsync();
        await SetTenantAsync(scenario.Manager, scenario.FacilityId, newTenant.EmailAddress);
        await ReportIssueAsync(scenario.Manager, scenario.FacilityId);
        await AssertCount(newTenant, scenario.FacilityId, 1);
        await AssertCount(scenario.Manager, scenario.FacilityId, 3);
        (await scenario.Tenant.GetAsync("/api/facilities/portfolio").JsonAsync(200)).Ids().Must().BeEmpty();
    }

    [Fact]
    public async Task PortfolioIsNotLimitedToTheFacilityListPageSize()
    {
        var manager = await RegisterAsync();
        for (var i = 0; i < 11; i++)
            await CreateFacilityAsync(manager, $"Property {i}");

        var result = await manager.GetAsync("/api/facilities/portfolio").JsonAsync(200);
        result.GetArrayLength().Must().Be(11);
    }

    private static async Task AssertCount(ApiUser user, Guid facilityId, int expected)
    {
        var portfolio = await user.GetAsync("/api/facilities/portfolio").JsonAsync(200);
        var issues = await user.GetAsync($"/api/issues?facilityId={facilityId}").JsonAsync(200);
        var openCount = issues.GetProperty("items").EnumerateArray()
            .Count(x => x.Text("status") is not ("Closed" or "Duplicate"));
        openCount.Must().Be(expected);
        portfolio.EnumerateArray().Single(x => x.Id() == facilityId)
            .GetProperty("openIssueCount").GetInt32().Must().Be(openCount);
    }

    private static async Task RepairIssue(ApiUser manager, Guid issueId)
    {
        var path = $"/api/issues/{issueId}";
        await manager.PatchAsync($"{path}/validate", new { }).StatusAsync(200);
        await manager.PatchAsync($"{path}/schedule-repair",
            new { repairerName = "Bob", repairerPhoneNumber = "0900" }).StatusAsync(200);
        await manager.PatchAsync($"{path}/mark-as-repaired", new { }).StatusAsync(200);
    }
}
