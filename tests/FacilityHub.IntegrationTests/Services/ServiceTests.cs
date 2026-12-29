using FacilityHub.Enums;
using FacilityHub.IntegrationTests.Infrastructure;
using FacilityHub.Models.Data;
using FacilityHub.Models.DTOs;
using FacilityHub.Models.Request;
using FacilityHub.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace FacilityHub.IntegrationTests.Services;

public class ServiceTests(ApiFixture api) : IntegrationTest(api)
{
    [Fact]
    public async Task StatisticsAreAllZeroForANewUser()
    {
        var user = await RegisterAsync();

        (await StatisticsAsync(user)).Must().Be(new StatisticsDto(0, 0, 0, 0, 0, 0));
    }

    [Fact]
    public async Task StatisticsCountEachRoleSeparately()
    {
        var scenario = await CreateScenarioAsync();
        await ReportIssueAsync(scenario.Tenant, scenario.FacilityId);
        var duplicateId = await ReportIssueAsync(scenario.Tenant, scenario.FacilityId);
        await scenario.Manager.PatchAsync($"/api/issues/{duplicateId}/mark-as-duplicate", new { }).StatusAsync(200);

        (await StatisticsAsync(scenario.Manager)).Must().Be(
            new StatisticsDto(FacilitiesRented: 0, FacilitiesOwned: 0, FacilitiesManaged: 1, IssuesFiled: 0,
                IssuesManaged: 2, IssuesResolved: 1));
        (await StatisticsAsync(scenario.Tenant)).Must().Be(
            new StatisticsDto(FacilitiesRented: 1, FacilitiesOwned: 0, FacilitiesManaged: 0, IssuesFiled: 2,
                IssuesManaged: 0, IssuesResolved: 0));
        (await StatisticsAsync(scenario.Stranger)).Must().Be(new StatisticsDto(0, 0, 0, 0, 0, 0));
    }

    [Fact]
    public async Task OwnersCountOnlyClosedOrDuplicateIssuesAsResolved()
    {
        var scenario = await CreateScenarioAsync();
        var filedId = await ReportIssueAsync(scenario.Tenant, scenario.FacilityId);

        (await StatisticsAsync(scenario.Owner)).Must().Be(
            new StatisticsDto(FacilitiesRented: 0, FacilitiesOwned: 1, FacilitiesManaged: 0, IssuesFiled: 0,
                IssuesManaged: 1, IssuesResolved: 0));

        var duplicateId = await ReportIssueAsync(scenario.Tenant, scenario.FacilityId);
        await scenario.Manager.PatchAsync($"/api/issues/{duplicateId}/mark-as-duplicate", new { }).StatusAsync(200);

        (await StatisticsAsync(scenario.Owner)).Must().Be(
            new StatisticsDto(FacilitiesRented: 0, FacilitiesOwned: 1, FacilitiesManaged: 0, IssuesFiled: 0,
                IssuesManaged: 2, IssuesResolved: 1));

        var path = $"/api/issues/{filedId}";
        await scenario.Manager.PatchAsync($"{path}/validate", new { }).StatusAsync(200);
        await scenario.Manager.PatchAsync($"{path}/schedule-repair", new { }).StatusAsync(200);
        await scenario.Manager.PatchAsync($"{path}/mark-as-repaired", new { }).StatusAsync(200);
        await scenario.Tenant.PatchAsync($"{path}/close").StatusAsync(200);

        (await StatisticsAsync(scenario.Owner)).Must().Be(
            new StatisticsDto(FacilitiesRented: 0, FacilitiesOwned: 1, FacilitiesManaged: 0, IssuesFiled: 0,
                IssuesManaged: 2, IssuesResolved: 2));
    }

    [Fact]
    public async Task StatisticsEndpointReturnsTheCallersNumbers()
    {
        var manager = await RegisterAsync();
        await CreateFacilityAsync(manager);

        var statistics = await manager.GetAsync("/api/statistics").JsonAsync(200);

        statistics.GetProperty("facilitiesManaged").GetInt32().Must().Be(1);
        statistics.GetProperty("facilitiesOwned").GetInt32().Must().Be(0);
    }

    [Theory]
    [InlineData("manager", true, true)]
    [InlineData("owner", true, true)]
    [InlineData("tenant", true, false)]
    [InlineData("stranger", false, false)]
    public async Task FacilityServiceLimitsAccessByRole(string role, bool canFind, bool canReadDocuments)
    {
        var scenario = await CreateScenarioAsync();
        var userId = scenario[role].Id;
        var document = await scenario.Manager
            .UploadAsync($"/api/facilities/{scenario.FacilityId}/documents", "lease.pdf").JsonAsync(201);

        var facility = await WithService((IFacilityService x) => x.FindById(userId, scenario.FacilityId));
        var facilities = await WithService((IFacilityService x) => x.GetAll(userId, new FacilityListReq()));
        var documents = await WithService((IFacilityService x) => x.GetAllDocuments(userId, scenario.FacilityId));
        var found = await WithService((IFacilityService x) =>
            x.FindDocument(userId, scenario.FacilityId, document.Id()));

        (facility is not null).Must().Be(canFind);
        facilities.Items.Any(x => x.Id == scenario.FacilityId).Must().Be(canFind);
        (documents.Count == 1).Must().Be(canReadDocuments);
        (found is not null).Must().Be(canReadDocuments);
    }

    [Fact]
    public async Task ArchivedFacilitiesStayFindableButLeaveTheDefaultList()
    {
        var scenario = await CreateScenarioAsync();
        await scenario.Owner.PostAsync($"/api/facilities/{scenario.FacilityId}/archive").StatusAsync(200);

        var listed = await WithService((IFacilityService x) => x.GetAll(scenario.Owner.Id, new FacilityListReq()));
        var found = await WithService((IFacilityService x) => x.FindById(scenario.Owner.Id, scenario.FacilityId));

        listed.Items.Must().BeEmpty();
        found.VerifyNullable().NotBeNull();
        found!.IsArchived.Must().BeTrue();
    }

    [Theory]
    [InlineData("manager", true)]
    [InlineData("owner", true)]
    [InlineData("tenant", true)]
    [InlineData("stranger", false)]
    public async Task IssueServiceLimitsAccessByRole(string role, bool hasAccess)
    {
        var scenario = await CreateScenarioAsync();
        var userId = scenario[role].Id;
        var issueId = await ReportIssueAsync(scenario.Tenant, scenario.FacilityId);
        var document = await scenario.Tenant.UploadAsync($"/api/issues/{issueId}/documents", "leak.jpg")
            .JsonAsync(201);
        await scenario.Tenant.PostAsync($"/api/issues/{issueId}/comments", new { body = "Any news?" })
            .StatusAsync(201);

        (await WithService((IIssueService x) => x.FindById(userId, issueId)) is not null).Must().Be(hasAccess);
        ((await WithService((IIssueService x) => x.GetAll(userId, new IssueListReq()))).Items.Count == 1).Must()
            .Be(hasAccess);
        ((await WithService((IIssueService x) => x.GetAllForFacility(userId, scenario.FacilityId))).Count == 1)
            .Must().Be(hasAccess);
        ((await WithService((IIssueService x) => x.GetLogs(userId, issueId))).Count == 1).Must().Be(hasAccess);
        ((await WithService((IIssueService x) => x.GetComments(userId, issueId))).Count == 1).Must().Be(hasAccess);
        ((await WithService((IIssueService x) => x.GetAllDocuments(userId, issueId))).Count == 1).Must()
            .Be(hasAccess);
        (await WithService((IIssueService x) => x.FindDocument(userId, issueId, document.Id())) is not null).Must()
            .Be(hasAccess);
    }

    [Fact]
    public async Task ManagerWhoFiledAnIssueOnAVacantFacilityCanReadIt()
    {
        var manager = await RegisterAsync();
        var facilityId = await CreateFacilityAsync(manager);
        var issueId = await ReportIssueAsync(manager, facilityId);

        (await WithService((IIssueService x) => x.FindById(manager.Id, issueId))).VerifyNullable().NotBeNull();
        ((await WithService((IIssueService x) => x.GetAll(manager.Id, new IssueListReq()))).Items.Count == 1).Must()
            .BeTrue();
        ((await WithService((IIssueService x) => x.GetAllForFacility(manager.Id, facilityId))).Count == 1).Must()
            .BeTrue();
    }

    [Fact]
    public async Task PreviousTenantKeepsAccessToIssuesTheyFiledButTheNewTenantDoesNotSeeThem()
    {
        var scenario = await CreateScenarioAsync();
        var issueId = await ReportIssueAsync(scenario.Tenant, scenario.FacilityId);
        var newTenant = await RegisterAsync();

        await SetTenantAsync(scenario.Manager, scenario.FacilityId, newTenant.EmailAddress);

        (await WithService((IIssueService x) => x.FindById(scenario.Tenant.Id, issueId))).VerifyNullable()
            .NotBeNull();
        (await WithService((IIssueService x) => x.FindById(newTenant.Id, issueId))).VerifyNullable().BeNull();
    }

    [Fact]
    public async Task ManagerWhoClaimsAnOwnerInvitationIsPromoted()
    {
        var manager = await RegisterAsync();
        var facilityId = await CreateFacilityAsync(manager);

        await AddOwnerAsync(manager, facilityId, manager);

        var facility = await WithDatabase(db => db.Facilities.AsNoTracking()
            .Include(x => x.Managers).Include(x => x.Owners).SingleAsync(x => x.Id == facilityId));
        facility.Managers.Must().BeEmpty();
        facility.Owners.Must().HaveCount(1);
        facility.Owners.Single().Id.Must().Be(manager.Id);
    }

    [Fact]
    public async Task ClaimingATenancyFailsAndSavesNothingWhenTheFacilityHasNoTenant()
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

        (await FindInvitationAsync(facilityId, emailAddress)).IsClaimed.Must().BeFalse();
        await claimant.GetAsync($"/api/facilities/{facilityId}").StatusAsync(404);
    }

    [Fact]
    public async Task TenancyPeriodIsStoredWithTheTenant()
    {
        var scenario = await CreateScenarioAsync();

        var facility = await WithService((IFacilityService x) =>
            x.FindById(scenario.Manager.Id, scenario.FacilityId));

        facility.VerifyNullable().NotBeNull();
        facility!.Tenant.VerifyNullable().NotBeNull();
        facility.Tenant!.History.Must().HaveCount(1);
        var period = facility.Tenant.History.Single();
        period.PeriodStart.Must().Be(new DateOnly(2024, 1, 1));
        period.PeriodEnd.Must().Be(new DateOnly(2024, 12, 31));
        period.PaidAt.Must().Be(new DateOnly(2023, 12, 20));
    }

    private Task<StatisticsDto> StatisticsAsync(ApiUser user) =>
        WithService((IStatisticService x) => x.Get(user.Id));
}
