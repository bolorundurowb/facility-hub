using FacilityHub.Enums;
using FacilityHub.IntegrationTests.Infrastructure;
using FacilityHub.Models.Data;
using FacilityHub.Models.DTOs;
using FacilityHub.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace FacilityHub.IntegrationTests.Services;

public class ServiceTests(ApiFixture api) : IntegrationTest(api)
{
    [Fact]
    public async Task Statistics_are_all_zero_for_a_new_user()
    {
        var user = await RegisterAsync();

        Assert.Equal(new StatisticsDto(0, 0, 0, 0, 0, 0), await StatisticsAsync(user));
    }

    [Fact]
    public async Task Statistics_count_each_role_separately()
    {
        var scenario = await CreateScenarioAsync();
        await ReportIssueAsync(scenario.Tenant, scenario.FacilityId);
        var duplicateId = await ReportIssueAsync(scenario.Tenant, scenario.FacilityId);
        await scenario.Manager.PatchAsync($"/api/issues/{duplicateId}/mark-as-duplicate", new { }).StatusAsync(200);

        Assert.Equal(
            new StatisticsDto(FacilitiesRented: 0, FacilitiesOwned: 0, FacilitiesManaged: 1, IssuesFiled: 0,
                IssuesManaged: 2, IssuesResolved: 1),
            await StatisticsAsync(scenario.Manager));
        Assert.Equal(
            new StatisticsDto(FacilitiesRented: 1, FacilitiesOwned: 0, FacilitiesManaged: 0, IssuesFiled: 2,
                IssuesManaged: 0, IssuesResolved: 0),
            await StatisticsAsync(scenario.Tenant));
        Assert.Equal(new StatisticsDto(0, 0, 0, 0, 0, 0), await StatisticsAsync(scenario.Stranger));
    }

    [Fact]
    public async Task Owners_count_only_closed_or_duplicate_issues_as_resolved()
    {
        var scenario = await CreateScenarioAsync();
        var filedId = await ReportIssueAsync(scenario.Tenant, scenario.FacilityId);

        Assert.Equal(
            new StatisticsDto(FacilitiesRented: 0, FacilitiesOwned: 1, FacilitiesManaged: 0, IssuesFiled: 0,
                IssuesManaged: 1, IssuesResolved: 0),
            await StatisticsAsync(scenario.Owner));

        var duplicateId = await ReportIssueAsync(scenario.Tenant, scenario.FacilityId);
        await scenario.Manager.PatchAsync($"/api/issues/{duplicateId}/mark-as-duplicate", new { }).StatusAsync(200);

        Assert.Equal(
            new StatisticsDto(FacilitiesRented: 0, FacilitiesOwned: 1, FacilitiesManaged: 0, IssuesFiled: 0,
                IssuesManaged: 2, IssuesResolved: 1),
            await StatisticsAsync(scenario.Owner));

        var path = $"/api/issues/{filedId}";
        await scenario.Manager.PatchAsync($"{path}/validate", new { }).StatusAsync(200);
        await scenario.Manager.PatchAsync($"{path}/schedule-repair", new { }).StatusAsync(200);
        await scenario.Manager.PatchAsync($"{path}/mark-as-repaired", new { }).StatusAsync(200);
        await scenario.Tenant.PatchAsync($"{path}/close").StatusAsync(200);

        Assert.Equal(
            new StatisticsDto(FacilitiesRented: 0, FacilitiesOwned: 1, FacilitiesManaged: 0, IssuesFiled: 0,
                IssuesManaged: 2, IssuesResolved: 2),
            await StatisticsAsync(scenario.Owner));
    }

    [Fact]
    public async Task Statistics_endpoint_returns_the_callers_numbers()
    {
        var manager = await RegisterAsync();
        await CreateFacilityAsync(manager);

        var statistics = await manager.GetAsync("/api/statistics").JsonAsync(200);

        Assert.Equal(1, statistics.GetProperty("facilitiesManaged").GetInt32());
        Assert.Equal(0, statistics.GetProperty("facilitiesOwned").GetInt32());
    }

    [Theory]
    [InlineData("manager", true, true)]
    [InlineData("owner", true, true)]
    [InlineData("tenant", true, false)]
    [InlineData("stranger", false, false)]
    public async Task Facility_service_limits_access_by_role(string role, bool canFind, bool canReadDocuments)
    {
        var scenario = await CreateScenarioAsync();
        var userId = scenario[role].Id;
        var document = await scenario.Manager
            .UploadAsync($"/api/facilities/{scenario.FacilityId}/documents", "lease.pdf").JsonAsync(201);

        var facility = await WithService((IFacilityService x) => x.FindById(userId, scenario.FacilityId));
        var facilities = await WithService((IFacilityService x) => x.GetAll(userId));
        var documents = await WithService((IFacilityService x) => x.GetAllDocuments(userId, scenario.FacilityId));
        var found = await WithService((IFacilityService x) =>
            x.FindDocument(userId, scenario.FacilityId, document.Id()));

        Assert.Equal(canFind, facility is not null);
        Assert.Equal(canFind, facilities.Any(x => x.Id == scenario.FacilityId));
        Assert.Equal(canReadDocuments, documents.Count == 1);
        Assert.Equal(canReadDocuments, found is not null);
    }

    [Theory]
    [InlineData("manager", true)]
    [InlineData("owner", true)]
    [InlineData("tenant", true)]
    [InlineData("stranger", false)]
    public async Task Issue_service_limits_access_by_role(string role, bool hasAccess)
    {
        var scenario = await CreateScenarioAsync();
        var userId = scenario[role].Id;
        var issueId = await ReportIssueAsync(scenario.Tenant, scenario.FacilityId);
        var document = await scenario.Tenant.UploadAsync($"/api/issues/{issueId}/documents", "leak.jpg")
            .JsonAsync(201);

        Assert.Equal(hasAccess, await WithService((IIssueService x) => x.FindById(userId, issueId)) is not null);
        Assert.Equal(hasAccess, (await WithService((IIssueService x) => x.GetAll(userId))).Count == 1);
        Assert.Equal(hasAccess,
            (await WithService((IIssueService x) => x.GetAllForFacility(userId, scenario.FacilityId))).Count == 1);
        Assert.Equal(hasAccess, (await WithService((IIssueService x) => x.GetLogs(userId, issueId))).Count == 1);
        Assert.Equal(hasAccess,
            (await WithService((IIssueService x) => x.GetAllDocuments(userId, issueId))).Count == 1);
        Assert.Equal(hasAccess,
            await WithService((IIssueService x) => x.FindDocument(userId, issueId, document.Id())) is not null);
    }

    [Fact]
    public async Task Previous_tenant_keeps_access_to_issues_they_filed_but_the_new_tenant_does_not_see_them()
    {
        var scenario = await CreateScenarioAsync();
        var issueId = await ReportIssueAsync(scenario.Tenant, scenario.FacilityId);
        var newTenant = await RegisterAsync();

        await SetTenantAsync(scenario.Manager, scenario.FacilityId, newTenant.EmailAddress);

        Assert.NotNull(await WithService((IIssueService x) => x.FindById(scenario.Tenant.Id, issueId)));
        Assert.Null(await WithService((IIssueService x) => x.FindById(newTenant.Id, issueId)));
    }

    [Fact]
    public async Task Manager_who_claims_an_owner_invitation_is_promoted()
    {
        var manager = await RegisterAsync();
        var facilityId = await CreateFacilityAsync(manager);

        await AddOwnerAsync(manager, facilityId, manager);

        var facility = await WithDatabase(db => db.Facilities.AsNoTracking()
            .Include(x => x.Managers).Include(x => x.Owners).SingleAsync(x => x.Id == facilityId));
        Assert.Empty(facility.Managers);
        Assert.Equal(manager.Id, Assert.Single(facility.Owners).Id);
    }

    [Fact]
    public async Task Claiming_a_tenancy_fails_and_saves_nothing_when_the_facility_has_no_tenant()
    {
        var manager = await RegisterAsync();
        var facilityId = await CreateFacilityAsync(manager);
        var emailAddress = NewEmailAddress();
        await WithDatabase(async db =>
        {
            var facility = await db.Facilities.SingleAsync(x => x.Id == facilityId);
            var inviter = await db.Users.SingleAsync(x => x.Id == manager.Id);
            db.FacilityInvitations.Add(new FacilityInvitation(facility, inviter,
                FacilityInvitationType.FacilityTenant, emailAddress));
            return await db.SaveChangesAsync();
        });
        var invitation = await FindInvitationAsync(facilityId, emailAddress);
        var claimant = await RegisterAsync(emailAddress: emailAddress);

        await ClaimAsync(claimant, invitation).MessageAsync(400, "Invalid invitation");

        Assert.False((await FindInvitationAsync(facilityId, emailAddress)).IsClaimed);
        await claimant.GetAsync($"/api/facilities/{facilityId}").StatusAsync(404);
    }

    [Fact]
    public async Task Tenancy_period_is_stored_with_the_tenant()
    {
        var scenario = await CreateScenarioAsync();

        var facility = await WithService((IFacilityService x) =>
            x.FindById(scenario.Manager.Id, scenario.FacilityId));

        var period = Assert.Single(facility!.Tenant!.History);
        Assert.Equal(new DateOnly(2024, 1, 1), period.PeriodStart);
        Assert.Equal(new DateOnly(2024, 12, 31), period.PeriodEnd);
        Assert.Equal(new DateOnly(2023, 12, 20), period.PaidAt);
    }

    private Task<StatisticsDto> StatisticsAsync(ApiUser user) =>
        WithService((IStatisticService x) => x.Get(user.Id));
}
