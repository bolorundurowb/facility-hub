using FacilityHub.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace FacilityHub.IntegrationTests;

/// <summary>
/// Uses the app with its database setup left exactly as it is in Startup. See <see cref="ApiFixture"/> for why the
/// other tests do not.
/// </summary>
public class DatabaseSetupTests(ApiFixture api) : IntegrationTest(api)
{
    [Fact]
    public async Task FacilitiesWithoutATenantAndTheirDocumentsWork()
    {
        var manager = WithUnmodifiedDatabaseSetup(await RegisterAsync());

        var facilityId = await CreateFacilityAsync(manager);
        var document = await manager.UploadAsync($"/api/facilities/{facilityId}/documents", "lease.pdf")
            .JsonAsync(201);

        await manager.GetAsync($"/api/facilities/{facilityId}").StatusAsync(200);
        var documents = await manager.GetAsync($"/api/facilities/{facilityId}/documents").JsonAsync(200);
        documents.Ids().Must().BeSequenceEqual([document.Id()]);
    }

    [Fact]
    public async Task KnownDefectSettingATenantIsAServerError()
    {
        var manager = WithUnmodifiedDatabaseSetup(await RegisterAsync());
        var tenant = await RegisterAsync();
        var facilityId = await CreateFacilityAsync(manager);

        var body = await ServerErrorAsync(
            manager.PostAsync("/api/invitations/tenant", TenantRequest(facilityId, tenant.EmailAddress)));

        body.Must().Contain("EnableDynamicJson");
        (await WithDatabase(db =>
            db.Facilities.AnyAsync(x => x.Id == facilityId && x.Tenant != null))).Must().BeFalse();
    }

    [Fact]
    public async Task KnownDefectExistingTenantsAndIssuesCannotBeRead()
    {
        var scenario = await CreateScenarioAsync();
        var issueId = await ReportIssueAsync(scenario.Tenant, scenario.FacilityId);
        var manager = WithUnmodifiedDatabaseSetup(scenario.Manager);

        (await ServerErrorAsync(manager.GetAsync($"/api/facilities/{scenario.FacilityId}"))).Must()
            .Contain("EnableDynamicJson");
        (await ServerErrorAsync(manager.GetAsync($"/api/issues/{issueId}"))).Must().Contain("EnableDynamicJson");
    }

    private ApiUser WithUnmodifiedDatabaseSetup(ApiUser user)
    {
        var client = Api.CreateClientForUnmodifiedDatabaseSetup();
        client.DefaultRequestHeaders.Authorization = user.Client.DefaultRequestHeaders.Authorization;
        return user with { Client = client };
    }

    private static async Task<string> ServerErrorAsync(Task<HttpResponseMessage> pending)
    {
        using var response = await pending;
        ((int)response.StatusCode).Must().Be(500);
        return await response.Content.ReadAsStringAsync();
    }
}
