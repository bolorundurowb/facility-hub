using FacilityHub.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace FacilityHub.IntegrationTests.Endpoints;

public class ListQueryTests(ApiFixture api) : IntegrationTest(api)
{
    [Fact]
    public async Task FacilityListReturnsOnePageWithATotalCountAndStableOrdering()
    {
        var manager = await RegisterAsync();
        var charlie = await CreateNamedFacilityAsync(manager, "Charlie Court", "3 River Road");
        var alpha = await CreateNamedFacilityAsync(manager, "Alpha Court", "1 River Road");
        var bravo = await CreateNamedFacilityAsync(manager, "Bravo Court", "2 River Road");

        var firstPage = await manager.GetAsync("/api/facilities?page=1&pageSize=2").JsonAsync(200);
        var secondPage = await manager.GetAsync("/api/facilities?page=2&pageSize=2").JsonAsync(200);

        firstPage.GetProperty("page").GetInt32().Must().Be(1);
        firstPage.GetProperty("pageSize").GetInt32().Must().Be(2);
        firstPage.GetProperty("totalCount").GetInt32().Must().Be(3);
        firstPage.ItemIds().Must().BeSequenceEqual([alpha, bravo]);
        secondPage.ItemIds().Must().BeSequenceEqual([charlie]);
        secondPage.GetProperty("totalCount").GetInt32().Must().Be(3);
    }

    [Fact]
    public async Task FacilityListCanBeSearchedAndFilteredByRole()
    {
        var scenario = await CreateScenarioAsync();
        var annexId = await CreateNamedFacilityAsync(scenario.Manager, "Palm Annex", "4 Marina Road");
        var lodgeId = await CreateNamedFacilityAsync(scenario.Owner, "Owner Lodge", "9 Owner Lane");

        var byName = await scenario.Manager.GetAsync("/api/facilities?search=palm").JsonAsync(200);
        var byAddress = await scenario.Manager.GetAsync("/api/facilities?search=marina").JsonAsync(200);
        var managed = await scenario.Manager.GetAsync("/api/facilities?role=managed").JsonAsync(200);
        var owned = await scenario.Owner.GetAsync("/api/facilities?role=owned").JsonAsync(200);
        var ownerManaged = await scenario.Owner.GetAsync("/api/facilities?role=managed").JsonAsync(200);
        var rented = await scenario.Tenant.GetAsync("/api/facilities?role=rented").JsonAsync(200);
        var tenantManaged = await scenario.Tenant.GetAsync("/api/facilities?role=managed").JsonAsync(200);

        byName.ItemIds().Must().BeSequenceEqual([annexId, scenario.FacilityId]);
        byAddress.ItemIds().Must().BeSequenceEqual([annexId, scenario.FacilityId]);
        managed.ItemIds().Must().BeSequenceEqual([annexId, scenario.FacilityId]);
        owned.ItemIds().Must().BeSequenceEqual([scenario.FacilityId]);
        ownerManaged.ItemIds().Must().BeSequenceEqual([lodgeId]);
        rented.ItemIds().Must().BeSequenceEqual([scenario.FacilityId]);
        tenantManaged.ItemIds().Must().BeEmpty();
        (await scenario.Stranger.GetAsync("/api/facilities?search=palm").JsonAsync(200)).ItemIds().Must().BeEmpty();
    }

    [Fact]
    public async Task IssueListReturnsOnePageWithATotalCountAndStableOrdering()
    {
        var scenario = await CreateScenarioAsync();
        var oldest = await ReportIssueAsync(scenario.Tenant, scenario.FacilityId);
        var middle = await ReportIssueAsync(scenario.Tenant, scenario.FacilityId);
        var newest = await ReportIssueAsync(scenario.Tenant, scenario.FacilityId);
        await SetFiledAtAsync(oldest, new DateTimeOffset(2024, 3, 1, 8, 0, 0, TimeSpan.Zero));
        await SetFiledAtAsync(middle, new DateTimeOffset(2024, 3, 2, 8, 0, 0, TimeSpan.Zero));
        await SetFiledAtAsync(newest, new DateTimeOffset(2024, 3, 3, 8, 0, 0, TimeSpan.Zero));

        var firstPage = await scenario.Manager.GetAsync("/api/issues?page=1&pageSize=2").JsonAsync(200);
        var secondPage = await scenario.Manager.GetAsync("/api/issues?page=2&pageSize=2").JsonAsync(200);

        firstPage.GetProperty("totalCount").GetInt32().Must().Be(3);
        firstPage.ItemIds().Must().BeSequenceEqual([newest, middle]);
        secondPage.ItemIds().Must().BeSequenceEqual([oldest]);
    }

    [Fact]
    public async Task IssueListCanBeSearchedAndFiltered()
    {
        var scenario = await CreateScenarioAsync();
        var otherFacilityId = await CreateNamedFacilityAsync(scenario.Manager, "Other Court", "8 Other Road");
        await SetTenantAsync(scenario.Manager, otherFacilityId, scenario.Tenant.EmailAddress);

        var leakId = await ReportIssueWithDescriptionAsync(scenario.Tenant, scenario.FacilityId, "The tap leaks");
        var windowId = await ReportIssueWithDescriptionAsync(scenario.Tenant, scenario.FacilityId, "Broken window");
        var otherId = await ReportIssueWithDescriptionAsync(scenario.Tenant, otherFacilityId, "The tap leaks");
        await scenario.Manager.PatchAsync($"/api/issues/{windowId}/validate", new { }).StatusAsync(200);
        await SetFiledAtAsync(leakId, new DateTimeOffset(2024, 3, 10, 9, 0, 0, TimeSpan.Zero));
        await SetFiledAtAsync(windowId, new DateTimeOffset(2024, 3, 12, 9, 0, 0, TimeSpan.Zero));
        await SetFiledAtAsync(otherId, new DateTimeOffset(2024, 4, 1, 9, 0, 0, TimeSpan.Zero));

        var leak = await scenario.Manager.GetAsync($"/api/issues/{leakId}").JsonAsync(200);
        var byCode = await scenario.Manager.GetAsync($"/api/issues?search={leak.Text("code")}").JsonAsync(200);
        var byDescription = await scenario.Manager.GetAsync("/api/issues?search=window").JsonAsync(200);
        var byStatus = await scenario.Manager.GetAsync("/api/issues?status=Validated").JsonAsync(200);
        var byFacility = await scenario.Manager.GetAsync($"/api/issues?facilityId={otherFacilityId}").JsonAsync(200);
        var byDate = await scenario.Manager
            .GetAsync("/api/issues?filedFrom=2024-03-11&filedTo=2024-03-12").JsonAsync(200);

        byCode.ItemIds().Must().BeSequenceEqual([leakId]);
        byDescription.ItemIds().Must().BeSequenceEqual([windowId]);
        byStatus.ItemIds().Must().BeSequenceEqual([windowId]);
        byFacility.ItemIds().Must().BeSequenceEqual([otherId]);
        byDate.ItemIds().Must().BeSequenceEqual([windowId]);
        (await scenario.Stranger.GetAsync($"/api/issues?facilityId={scenario.FacilityId}").JsonAsync(200))
            .ItemIds().Must().BeEmpty();
        (await scenario.Stranger.GetAsync("/api/issues?search=tap").JsonAsync(200)).ItemIds().Must().BeEmpty();
    }

    [Theory]
    [InlineData("/api/facilities?page=0")]
    [InlineData("/api/facilities?pageSize=0")]
    [InlineData("/api/facilities?pageSize=101")]
    [InlineData("/api/facilities?role=landlord")]
    [InlineData("/api/issues?page=0")]
    [InlineData("/api/issues?pageSize=101")]
    [InlineData("/api/issues?status=Unknown")]
    [InlineData("/api/issues?filedFrom=2024-03-12&filedTo=2024-03-11")]
    public async Task InvalidListQueriesAreRejected(string path)
    {
        var user = await RegisterAsync();

        await user.GetAsync(path).StatusAsync(412);
    }

    private static async Task<Guid> CreateNamedFacilityAsync(ApiUser manager, string name, string address) =>
        (await manager.PostAsync("/api/facilities", new { name, address }).JsonAsync(201)).Id();

    private static async Task<Guid> ReportIssueWithDescriptionAsync(ApiUser tenant, Guid facilityId,
        string description) =>
        (await tenant.PostAsync("/api/issues/report", new
        {
            facilityId,
            occurredAt = new DateTimeOffset(2024, 3, 1, 9, 30, 0, TimeSpan.FromHours(1)),
            description,
            location = "Kitchen",
            remedialAction = "Closed the valve",
            category = "Plumbing"
        }).JsonAsync(201)).Id();

    private Task SetFiledAtAsync(Guid issueId, DateTimeOffset filedAt) =>
        WithDatabase(db => db.Issues.Where(x => x.Id == issueId)
            .ExecuteUpdateAsync(setters => setters.SetProperty(x => x.FiledAt, filedAt)));
}
