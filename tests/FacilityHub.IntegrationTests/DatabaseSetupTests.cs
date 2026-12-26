using FacilityHub.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace FacilityHub.IntegrationTests;

/// <summary>
/// Uses the app with its database setup left exactly as it is in Startup. See <see cref="ApiFixture"/>.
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
    public async Task Setting_a_tenant_succeeds()
    {
        var manager = WithUnmodifiedDatabaseSetup(await RegisterAsync());
        var tenant = await RegisterAsync("Tara", "Tenant");
        var facilityId = await CreateFacilityAsync(manager);

        var created = await manager.PostAsync("/api/invitations/tenant", TenantRequest(facilityId, tenant.EmailAddress))
            .JsonAsync(201);

        Assert.Equal("Tara Tenant", created.Text("name"));
        var facility = await manager.GetAsync($"/api/facilities/{facilityId}").JsonAsync(200);
        Assert.Equal("Tara Tenant", facility.GetProperty("tenant").Text("name"));
        Assert.True(await WithDatabase(db =>
            db.Facilities.AnyAsync(x => x.Id == facilityId && x.Tenant != null)));
    }

    [Fact]
    public async Task Facilities_with_tenants_and_issues_with_logs_can_be_read()
    {
        var scenario = await CreateScenarioAsync();
        var tenant = WithUnmodifiedDatabaseSetup(scenario.Tenant);
        var manager = WithUnmodifiedDatabaseSetup(scenario.Manager);
        var issueId = await ReportIssueAsync(tenant, scenario.FacilityId);

        var facility = await manager.GetAsync($"/api/facilities/{scenario.FacilityId}").JsonAsync(200);
        Assert.Equal("Tara Tenant", facility.GetProperty("tenant").Text("name"));

        var issue = await manager.GetAsync($"/api/issues/{issueId}").JsonAsync(200);
        Assert.Equal(issueId, issue.Id());
        Assert.Equal("Filed", issue.Text("status"));

        var log = await manager.GetAsync($"/api/issues/{issueId}/logs").JsonAsync(200);
        var entry = Assert.Single(log.EnumerateArray());
        Assert.Equal("Filed", entry.Text("transitionedTo"));
    }

    private ApiUser WithUnmodifiedDatabaseSetup(ApiUser user)
    {
        var client = Api.CreateClientForUnmodifiedDatabaseSetup();
        client.DefaultRequestHeaders.Authorization = user.Client.DefaultRequestHeaders.Authorization;
        return user with { Client = client };
    }
}
