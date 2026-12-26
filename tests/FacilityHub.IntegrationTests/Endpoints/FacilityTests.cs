using FacilityHub.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace FacilityHub.IntegrationTests.Endpoints;

public class FacilityTests(ApiFixture api) : IntegrationTest(api)
{
    [Fact]
    public async Task Created_facility_keeps_its_location_and_belongs_to_its_creator()
    {
        var manager = await RegisterAsync();

        var created = await manager.PostAsync("/api/facilities", new
        {
            name = "Palm Court",
            address = "1 Marina Road",
            location = new { longitude = 3.4, latitude = 6.5 }
        }).JsonAsync(201);

        var loaded = await manager.GetAsync($"/api/facilities/{created.Id()}").JsonAsync(200);
        Assert.Equal("Palm Court", loaded.Text("name"));
        Assert.Equal("1 Marina Road", loaded.Text("address"));
        Assert.Equal(3.4, loaded.GetProperty("location").GetProperty("longitude").GetDouble());
        Assert.Equal(6.5, loaded.GetProperty("location").GetProperty("latitude").GetDouble());
        Assert.False(loaded.GetProperty("isTenant").GetBoolean());

        var all = await manager.GetAsync("/api/facilities").JsonAsync(200);
        Assert.Equal([created.Id()], all.Ids());
    }

    [Fact]
    public async Task Creating_a_facility_validates_the_nested_location()
    {
        var manager = await RegisterAsync();

        var invalidFields = await manager.PostAsync("/api/facilities",
            new { name = "", address = "", location = new { longitude = 200, latitude = 100 } }).InvalidFieldsAsync();

        Assert.Equal(["Address", "Location.Latitude", "Location.Longitude", "Name"], invalidFields);
    }

    [Fact]
    public async Task Creating_a_facility_is_forbidden_when_the_account_no_longer_exists()
    {
        var user = await RegisterDeletedUserAsync();

        await user.PostAsync("/api/facilities", new { name = "Palm Court", address = "1 Marina Road" })
            .MessageAsync(403, "User account not found");
    }

    [Theory]
    [InlineData("manager", false)]
    [InlineData("owner", false)]
    [InlineData("tenant", true)]
    public async Task Everyone_connected_to_a_facility_can_see_it(string role, bool isTenant)
    {
        var scenario = await CreateScenarioAsync();

        var facility = await scenario[role].GetAsync($"/api/facilities/{scenario.FacilityId}").JsonAsync(200);
        var all = await scenario[role].GetAsync("/api/facilities").JsonAsync(200);

        Assert.Equal(isTenant, facility.GetProperty("isTenant").GetBoolean());
        Assert.Equal("Tara Tenant", facility.GetProperty("tenant").Text("name"));
        Assert.Equal([scenario.FacilityId], all.Ids());
    }

    [Fact]
    public async Task Stranger_cannot_see_or_change_a_facility()
    {
        var scenario = await CreateScenarioAsync();
        await scenario.Manager.UploadAsync($"/api/facilities/{scenario.FacilityId}/documents", "lease.pdf")
            .StatusAsync(201);
        await ReportIssueAsync(scenario.Tenant, scenario.FacilityId);
        var path = $"/api/facilities/{scenario.FacilityId}";

        Assert.Empty((await scenario.Stranger.GetAsync("/api/facilities").JsonAsync(200)).Ids());
        await scenario.Stranger.GetAsync(path).MessageAsync(404, "Facility not found");
        await scenario.Stranger.UploadAsync($"{path}/documents", "lease.pdf").MessageAsync(404, "Facility not found");
        // The list endpoints return an empty list rather than an error.
        Assert.Empty((await scenario.Stranger.GetAsync($"{path}/documents").JsonAsync(200)).Ids());
        Assert.Empty((await scenario.Stranger.GetAsync($"{path}/issues").JsonAsync(200)).Ids());
    }

    [Theory]
    [InlineData("manager")]
    [InlineData("owner")]
    public async Task Manager_and_owner_can_upload_list_and_delete_documents(string role)
    {
        var scenario = await CreateScenarioAsync();
        var user = scenario[role];
        var path = $"/api/facilities/{scenario.FacilityId}/documents";
        byte[] content = [9, 8, 7, 6];

        var uploaded = await user.UploadAsync(path, "lease.pdf", "TenancyAgreement", content).JsonAsync(201);

        Assert.Equal("lease.pdf", uploaded.Text("fileName"));
        Assert.Equal("TenancyAgreement", uploaded.Text("type"));
        Assert.Equal(content.Length, uploaded.GetProperty("fileSize").GetInt64());
        var externalId = await ExternalIdAsync(uploaded.Id());
        Assert.Equal(content, Api.Media.Find(externalId));
        Assert.Equal([uploaded.Id()], (await user.GetAsync(path).JsonAsync(200)).Ids());

        await user.DeleteAsync($"{path}/{uploaded.Id()}").MessageAsync(200, "Document deleted successfully");

        Assert.Null(Api.Media.Find(externalId));
        Assert.Empty((await user.GetAsync(path).JsonAsync(200)).Ids());
        await user.DeleteAsync($"{path}/{uploaded.Id()}").MessageAsync(404, "Document not found");
    }

    [Fact]
    public async Task Documents_are_listed_with_the_newest_first()
    {
        var manager = await RegisterAsync();
        var path = $"/api/facilities/{await CreateFacilityAsync(manager)}/documents";
        var older = (await manager.UploadAsync(path, "older.pdf").JsonAsync(201)).Id();
        var newer = (await manager.UploadAsync(path, "newer.pdf").JsonAsync(201)).Id();

        Assert.Equal([newer, older], (await manager.GetAsync(path).JsonAsync(200)).Ids());
    }

    [Fact]
    public async Task Known_defect_tenant_can_add_facility_documents_but_cannot_list_or_delete_them()
    {
        var scenario = await CreateScenarioAsync();
        var path = $"/api/facilities/{scenario.FacilityId}/documents";

        var uploaded = await scenario.Tenant.UploadAsync(path, "lease.pdf").JsonAsync(201);

        Assert.Empty((await scenario.Tenant.GetAsync(path).JsonAsync(200)).Ids());
        await scenario.Tenant.DeleteAsync($"{path}/{uploaded.Id()}").StatusAsync(404);
        Assert.Equal([uploaded.Id()], (await scenario.Manager.GetAsync(path).JsonAsync(200)).Ids());
    }

    [Fact]
    public async Task Document_cannot_be_deleted_through_another_facility()
    {
        var manager = await RegisterAsync();
        var facilityId = await CreateFacilityAsync(manager);
        var otherFacilityId = await CreateFacilityAsync(manager, "Other Court");
        var document = await manager.UploadAsync($"/api/facilities/{facilityId}/documents", "lease.pdf").JsonAsync(201);

        await manager.DeleteAsync($"/api/facilities/{otherFacilityId}/documents/{document.Id()}").StatusAsync(404);
    }

    [Fact]
    public async Task Document_upload_rejects_unsupported_files_and_reports_storage_failures()
    {
        var manager = await RegisterAsync();
        var path = $"/api/facilities/{await CreateFacilityAsync(manager)}/documents";

        Assert.Equal(["File"], await manager.UploadAsync(path, "script.exe").InvalidFieldsAsync());
        Assert.Equal(["File"], await manager.UploadAsync(path, "empty.pdf", content: []).InvalidFieldsAsync());
        await manager.UploadAsync(path, FakeMediaHandlerService.FileNameThatFailsToUpload)
            .MessageAsync(400, "Document upload failed.");

        Assert.Empty((await manager.GetAsync(path).JsonAsync(200)).Ids());
    }

    [Theory]
    [InlineData("manager")]
    [InlineData("owner")]
    [InlineData("tenant")]
    public async Task Facility_issues_are_visible_to_everyone_connected_to_it(string role)
    {
        var scenario = await CreateScenarioAsync();
        var issueId = await ReportIssueAsync(scenario.Tenant, scenario.FacilityId);

        var issues = await scenario[role].GetAsync($"/api/facilities/{scenario.FacilityId}/issues").JsonAsync(200);

        Assert.Equal([issueId], issues.Ids());
    }

    private Task<string> ExternalIdAsync(Guid documentId) =>
        WithDatabase(db => db.Documents.Where(x => x.Id == documentId).Select(x => x.ExternalId).SingleAsync());
}
