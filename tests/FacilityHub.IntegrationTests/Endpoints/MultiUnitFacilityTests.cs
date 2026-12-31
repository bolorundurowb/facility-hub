using FacilityHub.IntegrationTests.Infrastructure;

namespace FacilityHub.IntegrationTests.Endpoints;

public class MultiUnitFacilityTests(ApiFixture api) : IntegrationTest(api)
{
    [Fact]
    public async Task BuildingAndUnitRolesControlFacilitiesIssuesDocumentsAndInvitations()
    {
        var manager = await RegisterAsync();
        var owner = await RegisterAsync();
        var unitManager = await RegisterAsync();
        var tenantA = await RegisterAsync();
        var tenantB = await RegisterAsync();
        var stranger = await RegisterAsync();
        var building = await CreateFacilityAsync(manager, "Palm Court");
        await AddOwnerAsync(manager, building, owner);
        var path = $"/api/facilities/{building}";
        var unitA = (await owner.PostAsync($"{path}/units", new { name = "Flat A" }).JsonAsync(201)).Id();
        var unitB = (await manager.PostAsync($"{path}/units", new { name = "Flat B", address = "2 Marina Road" }).JsonAsync(201)).Id();
        var a = $"/api/facilities/{unitA}";
        var b = $"/api/facilities/{unitB}";

        var parent = await owner.GetAsync(path).JsonAsync(200);
        parent.GetProperty("isBuilding").GetBoolean().Must().BeTrue();
        parent.GetProperty("units").Ids().Must().BeEquivalentTo(new[] { unitA, unitB });
        var inherited = await owner.GetAsync(a).JsonAsync(200);
        inherited.GetProperty("parentId").GetGuid().Must().Be(building);
        inherited.Text("parentName").Must().Be("Palm Court");
        inherited.Text("address").Must().Be("1 Marina Road");
        inherited.GetProperty("isOwner").GetBoolean().Must().BeTrue();
        inherited.GetProperty("inheritedOwners").Ids().Must().Contain(owner.Id);
        (await manager.GetAsync(b).JsonAsync(200)).Text("address").Must().Be("2 Marina Road");

        await AddManagerAsync(manager, unitA, unitManager);
        await SetTenantAsync(owner, unitA, tenantA.EmailAddress);
        await SetTenantAsync(manager, unitB, tenantB.EmailAddress);
        await unitManager.GetAsync(a).StatusAsync(200);
        await unitManager.GetAsync(b).StatusAsync(404);
        await unitManager.GetAsync(path).StatusAsync(404);
        await tenantA.GetAsync(b).StatusAsync(404);
        await tenantA.GetAsync(path).StatusAsync(404);
        await stranger.GetAsync(a).StatusAsync(404);
        await tenantA.PostAsync($"{a}/units", new { name = "Forbidden" }).StatusAsync(404);
        await owner.PostAsync($"{a}/units", new { name = "Nested" }).StatusAsync(400);

        var tenantDetails = await tenantA.GetAsync(a).JsonAsync(200);
        tenantDetails.GetProperty("canViewParent").GetBoolean().Must().BeFalse();
        tenantDetails.GetProperty("units").GetArrayLength().Must().Be(0);
        (await tenantA.GetAsync("/api/facilities").JsonAsync(200)).ItemIds().Must().BeEquivalentTo(new[] { unitA });
        (await manager.GetAsync("/api/facilities?role=Managed").JsonAsync(200)).ItemIds()
            .Must().BeEquivalentTo(new[] { building, unitA, unitB });
        (await owner.GetAsync("/api/facilities?role=Owned").JsonAsync(200)).ItemIds()
            .Must().BeEquivalentTo(new[] { building, unitA, unitB });

        var issueA = await ReportIssueAsync(tenantA, unitA);
        var issueB = await ReportIssueAsync(tenantB, unitB);
        var shared = await ReportIssueAsync(manager, building);
        var sharedPath = $"/api/issues/{shared}";

        (await owner.GetAsync($"{path}/issues").JsonAsync(200)).Ids()
            .Must().BeEquivalentTo(new[] { issueA, issueB, shared });
        (await tenantA.GetAsync($"{a}/issues").JsonAsync(200)).Ids()
            .Must().BeEquivalentTo(new[] { issueA, shared });
        (await tenantA.GetAsync("/api/issues").JsonAsync(200)).ItemIds()
            .Must().BeEquivalentTo(new[] { issueA, shared });
        (await tenantB.GetAsync($"{b}/issues").JsonAsync(200)).Ids()
            .Must().BeEquivalentTo(new[] { issueB, shared });
        (await unitManager.GetAsync($"{a}/issues").JsonAsync(200)).Ids()
            .Must().BeEquivalentTo(new[] { issueA });
        await tenantA.GetAsync($"/api/issues/{issueB}").StatusAsync(404);
        await stranger.GetAsync(sharedPath).StatusAsync(404);
        var sharedDetail = await tenantA.GetAsync(sharedPath).JsonAsync(200);
        sharedDetail.GetProperty("isBuildingWide").GetBoolean().Must().BeTrue();
        sharedDetail.GetProperty("canContribute").GetBoolean().Must().BeFalse();
        await tenantA.GetAsync($"{sharedPath}/logs").StatusAsync(200);
        await tenantA.GetAsync($"{sharedPath}/comments").StatusAsync(200);
        await tenantA.PostAsync($"{sharedPath}/comments", new { body = "Forbidden" }).StatusAsync(403);
        await tenantA.PatchAsync($"{sharedPath}/validate", new { }).StatusAsync(403);
        await owner.PatchAsync($"/api/issues/{issueA}/validate", new { }).StatusAsync(200);

        await owner.UploadAsync($"{a}/documents", "unit.pdf").StatusAsync(201);
        await manager.UploadAsync($"{path}/documents", "building.pdf").StatusAsync(201);
        (await manager.GetAsync($"{a}/documents").JsonAsync(200)).GetArrayLength().Must().Be(1);
        (await unitManager.GetAsync($"{path}/documents").JsonAsync(200)).GetArrayLength().Must().Be(0);
        (await tenantA.GetAsync($"{path}/documents").JsonAsync(200)).GetArrayLength().Must().Be(0);
        await owner.GetAsync($"/api/invitations/facility/{unitA}").StatusAsync(200);
        await tenantA.GetAsync($"/api/invitations/facility/{unitA}").StatusAsync(404);

        var portfolio = await owner.GetAsync("/api/facilities/portfolio").JsonAsync(200);
        portfolio.EnumerateArray().Single(x => x.Id() == building).GetProperty("openIssueCount").GetInt32().Must().Be(3);
        parent = await owner.GetAsync(path).JsonAsync(200);
        parent.GetProperty("units").EnumerateArray().Single(x => x.Id() == unitA)
            .GetProperty("openIssueCount").GetInt32().Must().Be(1);
        var statistics = await owner.GetAsync("/api/statistics").JsonAsync(200);
        statistics.GetProperty("facilitiesOwned").GetInt32().Must().Be(3);
        statistics.GetProperty("issuesManaged").GetInt32().Must().Be(3);
        var tenantStats = await tenantA.GetAsync("/api/statistics").JsonAsync(200);
        tenantStats.GetProperty("facilitiesRented").GetInt32().Must().Be(1);
        tenantStats.GetProperty("issuesManaged").GetInt32().Must().Be(0);
        await tenantA.GetAsync("/api/statistics/insights").StatusAsync(200);
        await owner.GetAsync("/api/statistics/insights").StatusAsync(200);
        await owner.PostAsync($"{path}/archive").StatusAsync(400);
        await owner.PostAsync("/api/invitations/tenant", TenantRequest(building, stranger.EmailAddress)).StatusAsync(400);

        // Parent membership is live: removing a building manager also removes their inherited unit access.
        await owner.DeleteAsync($"{path}/managers/{manager.Id}").StatusAsync(200);
        await manager.GetAsync(a).StatusAsync(404);
        await unitManager.GetAsync(a).StatusAsync(200);
    }

    [Fact]
    public async Task OccupiedFacilitiesRemainSingleAndArchivedBuildingsCannotGainUnits()
    {
        var scenario = await CreateScenarioAsync();
        var path = $"/api/facilities/{scenario.FacilityId}";
        await scenario.Owner.PostAsync($"{path}/units", new { name = "Flat A" }).StatusAsync(400);
        var existing = await scenario.Tenant.GetAsync(path).JsonAsync(200);
        existing.GetProperty("isBuilding").GetBoolean().Must().BeFalse();
        existing.GetProperty("parentId").ValueKind.Must().Be(System.Text.Json.JsonValueKind.Null);

        await scenario.Owner.DeleteAsync($"{path}/tenancy").StatusAsync(200);
        var unit = (await scenario.Owner.PostAsync($"{path}/units", new { name = "Flat A" }).JsonAsync(201)).Id();
        await scenario.Owner.PostAsync($"/api/facilities/{unit}/archive").StatusAsync(200);
        await scenario.Owner.PostAsync($"{path}/archive").StatusAsync(200);
        await scenario.Owner.PostAsync($"{path}/units", new { name = "Flat B" }).StatusAsync(400);
    }
}
