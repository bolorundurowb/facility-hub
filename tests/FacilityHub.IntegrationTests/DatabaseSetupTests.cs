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
    public async Task Facilities_without_a_tenant_and_their_documents_work()
    {
        var manager = WithUnmodifiedDatabaseSetup(await RegisterAsync());

        var facilityId = await CreateFacilityAsync(manager);
        var document = await manager.UploadAsync($"/api/facilities/{facilityId}/documents", "lease.pdf")
            .JsonAsync(201);

        await manager.GetAsync($"/api/facilities/{facilityId}").StatusAsync(200);
        var documents = await manager.GetAsync($"/api/facilities/{facilityId}/documents").JsonAsync(200);
        Assert.Equal([document.Id()], documents.Ids());
    }

    [Fact]
    public async Task Known_defect_setting_a_tenant_is_a_server_error()
    {
        var manager = WithUnmodifiedDatabaseSetup(await RegisterAsync());
        var tenant = await RegisterAsync();
        var facilityId = await CreateFacilityAsync(manager);

        var body = await ServerErrorAsync(
            manager.PostAsync("/api/invitations/tenant", TenantRequest(facilityId, tenant.EmailAddress)));

        Assert.Contains("EnableDynamicJson", body);
        Assert.False(await WithDatabase(db =>
            db.Facilities.AnyAsync(x => x.Id == facilityId && x.Tenant != null)));
    }

    [Fact]
    public async Task Known_defect_existing_tenants_and_issues_cannot_be_read()
    {
        var scenario = await CreateScenarioAsync();
        var issueId = await ReportIssueAsync(scenario.Tenant, scenario.FacilityId);
        var manager = WithUnmodifiedDatabaseSetup(scenario.Manager);

        Assert.Contains("EnableDynamicJson",
            await ServerErrorAsync(manager.GetAsync($"/api/facilities/{scenario.FacilityId}")));
        Assert.Contains("EnableDynamicJson", await ServerErrorAsync(manager.GetAsync($"/api/issues/{issueId}")));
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
        Assert.Equal(500, (int)response.StatusCode);
        return await response.Content.ReadAsStringAsync();
    }
}
