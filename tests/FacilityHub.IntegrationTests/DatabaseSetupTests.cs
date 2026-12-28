using FacilityHub.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace FacilityHub.IntegrationTests;

/// <summary>
/// Uses the app with its database setup left exactly as it is in Startup. See <see cref="ApiFixture"/>.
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
    public async Task SettingATenantSucceeds()
    {
        var manager = WithUnmodifiedDatabaseSetup(await RegisterAsync());
        var tenant = await RegisterAsync("Tara", "Tenant");
        var facilityId = await CreateFacilityAsync(manager);

        var created = await manager.PostAsync("/api/invitations/tenant", TenantRequest(facilityId, tenant.EmailAddress))
            .JsonAsync(201);

        created.Text("name").Must().Be("Tara Tenant");
        var facility = await manager.GetAsync($"/api/facilities/{facilityId}").JsonAsync(200);
        facility.GetProperty("tenant").Text("name").Must().Be("Tara Tenant");
        (await WithDatabase(db =>
            db.Facilities.AnyAsync(x => x.Id == facilityId && x.Tenant != null))).Must().BeTrue();
    }

    [Fact]
    public async Task FacilitiesWithTenantsAndIssuesWithLogsCanBeRead()
    {
        var scenario = await CreateScenarioAsync();
        var tenant = WithUnmodifiedDatabaseSetup(scenario.Tenant);
        var manager = WithUnmodifiedDatabaseSetup(scenario.Manager);
        var issueId = await ReportIssueAsync(tenant, scenario.FacilityId);

        var facility = await manager.GetAsync($"/api/facilities/{scenario.FacilityId}").JsonAsync(200);
        facility.GetProperty("tenant").Text("name").Must().Be("Tara Tenant");

        var issue = await manager.GetAsync($"/api/issues/{issueId}").JsonAsync(200);
        issue.Id().Must().Be(issueId);
        issue.Text("status").Must().Be("Filed");
        issue.Text("priority").Must().Be("Medium");
        issue.Text("category").Must().Be("Plumbing");

        var log = await manager.GetAsync($"/api/issues/{issueId}/logs").JsonAsync(200);
        var entries = log.EnumerateArray().ToList();
        entries.Must().HaveCount(1);
        entries.Single().Text("transitionedTo").Must().Be("Filed");
    }

    private ApiUser WithUnmodifiedDatabaseSetup(ApiUser user)
    {
        var client = Api.CreateClientForUnmodifiedDatabaseSetup();
        client.DefaultRequestHeaders.Authorization = user.Client.DefaultRequestHeaders.Authorization;
        return user with { Client = client };
    }
}
