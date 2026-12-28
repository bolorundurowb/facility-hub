using FacilityHub.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace FacilityHub.IntegrationTests.Endpoints;

public class FacilityTests(ApiFixture api) : IntegrationTest(api)
{
    [Fact]
    public async Task CreatedFacilityKeepsItsLocationAndBelongsToItsCreator()
    {
        var manager = await RegisterAsync();

        var created = await manager.PostAsync("/api/facilities", new
        {
            name = "Palm Court",
            address = "1 Marina Road",
            location = new { longitude = 3.4, latitude = 6.5 }
        }).JsonAsync(201);

        var loaded = await manager.GetAsync($"/api/facilities/{created.Id()}").JsonAsync(200);
        loaded.Text("name").Must().Be("Palm Court");
        loaded.Text("address").Must().Be("1 Marina Road");
        loaded.GetProperty("location").GetProperty("longitude").GetDouble().Must().Be(3.4);
        loaded.GetProperty("location").GetProperty("latitude").GetDouble().Must().Be(6.5);
        loaded.GetProperty("isTenant").GetBoolean().Must().BeFalse();

        var all = await manager.GetAsync("/api/facilities").JsonAsync(200);
        all.ItemIds().Must().BeSequenceEqual([created.Id()]);
        all.GetProperty("totalCount").GetInt32().Must().Be(1);
    }

    [Fact]
    public async Task CreatingAFacilityValidatesTheNestedLocation()
    {
        var manager = await RegisterAsync();

        var invalidFields = await manager.PostAsync("/api/facilities",
            new { name = "", address = "", location = new { longitude = 200, latitude = 100 } }).InvalidFieldsAsync();

        invalidFields.Must().BeSequenceEqual(["Address", "Location.Latitude", "Location.Longitude", "Name"]);
    }

    [Fact]
    public async Task CreatingAFacilityIsForbiddenWhenTheAccountNoLongerExists()
    {
        var user = await RegisterDeletedUserAsync();

        await user.PostAsync("/api/facilities", new { name = "Palm Court", address = "1 Marina Road" })
            .MessageAsync(403, "User account not found");
    }

    [Theory]
    [InlineData("manager", false)]
    [InlineData("owner", false)]
    [InlineData("tenant", true)]
    public async Task EveryoneConnectedToAFacilityCanSeeIt(string role, bool isTenant)
    {
        var scenario = await CreateScenarioAsync();

        var facility = await scenario[role].GetAsync($"/api/facilities/{scenario.FacilityId}").JsonAsync(200);
        var all = await scenario[role].GetAsync("/api/facilities").JsonAsync(200);

        facility.GetProperty("isTenant").GetBoolean().Must().Be(isTenant);
        facility.GetProperty("tenant").Text("name").Must().Be("Tara Tenant");
        all.ItemIds().Must().BeSequenceEqual([scenario.FacilityId]);
    }

    [Fact]
    public async Task StrangerCannotSeeOrChangeAFacility()
    {
        var scenario = await CreateScenarioAsync();
        await scenario.Manager.UploadAsync($"/api/facilities/{scenario.FacilityId}/documents", "lease.pdf")
            .StatusAsync(201);
        await ReportIssueAsync(scenario.Tenant, scenario.FacilityId);
        var path = $"/api/facilities/{scenario.FacilityId}";

        (await scenario.Stranger.GetAsync("/api/facilities").JsonAsync(200)).ItemIds().Must().BeEmpty();
        await scenario.Stranger.GetAsync(path).MessageAsync(404, "Facility not found");
        await scenario.Stranger.UploadAsync($"{path}/documents", "lease.pdf").MessageAsync(404, "Facility not found");
        // The list endpoints return an empty list rather than an error.
        (await scenario.Stranger.GetAsync($"{path}/documents").JsonAsync(200)).Ids().Must().BeEmpty();
        (await scenario.Stranger.GetAsync($"{path}/issues").JsonAsync(200)).Ids().Must().BeEmpty();
    }

    [Theory]
    [InlineData("manager")]
    [InlineData("owner")]
    public async Task ManagerAndOwnerCanUploadListAndDeleteDocuments(string role)
    {
        var scenario = await CreateScenarioAsync();
        var user = scenario[role];
        var path = $"/api/facilities/{scenario.FacilityId}/documents";
        byte[] content = [9, 8, 7, 6];

        var uploaded = await user.UploadAsync(path, "lease.pdf", "TenancyAgreement", content).JsonAsync(201);

        uploaded.Text("fileName").Must().Be("lease.pdf");
        uploaded.Text("type").Must().Be("TenancyAgreement");
        uploaded.GetProperty("fileSize").GetInt64().Must().Be(content.Length);
        var externalId = await ExternalIdAsync(uploaded.Id());
        var stored = Api.Media.Find(externalId);
        stored.VerifyNullable().NotBeNull();
        stored!.Must().BeSequenceEqual(content);
        (await user.GetAsync(path).JsonAsync(200)).Ids().Must().BeSequenceEqual([uploaded.Id()]);

        await user.DeleteAsync($"{path}/{uploaded.Id()}").MessageAsync(200, "Document deleted successfully");

        Api.Media.Find(externalId).VerifyNullable().BeNull();
        (await user.GetAsync(path).JsonAsync(200)).Ids().Must().BeEmpty();
        await user.DeleteAsync($"{path}/{uploaded.Id()}").MessageAsync(404, "Document not found");
    }

    [Fact]
    public async Task DocumentsAreListedWithTheNewestFirst()
    {
        var manager = await RegisterAsync();
        var path = $"/api/facilities/{await CreateFacilityAsync(manager)}/documents";
        var older = (await manager.UploadAsync(path, "older.pdf").JsonAsync(201)).Id();
        var newer = (await manager.UploadAsync(path, "newer.pdf").JsonAsync(201)).Id();

        (await manager.GetAsync(path).JsonAsync(200)).Ids().Must().BeSequenceEqual([newer, older]);
    }

    [Fact]
    public async Task TenantCannotAddFacilityDocuments()
    {
        var scenario = await CreateScenarioAsync();
        var path = $"/api/facilities/{scenario.FacilityId}/documents";

        await scenario.Tenant.UploadAsync(path, "lease.pdf")
            .MessageAsync(403, "You cannot upload documents to this facility");

        (await scenario.Tenant.GetAsync(path).JsonAsync(200)).Ids().Must().BeEmpty();
        (await scenario.Manager.GetAsync(path).JsonAsync(200)).Ids().Must().BeEmpty();
    }

    [Fact]
    public async Task DocumentCannotBeDeletedThroughAnotherFacility()
    {
        var manager = await RegisterAsync();
        var facilityId = await CreateFacilityAsync(manager);
        var otherFacilityId = await CreateFacilityAsync(manager, "Other Court");
        var document = await manager.UploadAsync($"/api/facilities/{facilityId}/documents", "lease.pdf").JsonAsync(201);

        await manager.DeleteAsync($"/api/facilities/{otherFacilityId}/documents/{document.Id()}").StatusAsync(404);
    }

    [Fact]
    public async Task DocumentUploadRejectsUnsupportedFilesAndReportsStorageFailures()
    {
        var manager = await RegisterAsync();
        var path = $"/api/facilities/{await CreateFacilityAsync(manager)}/documents";

        (await manager.UploadAsync(path, "script.exe").InvalidFieldsAsync()).Must().BeSequenceEqual(["File"]);
        (await manager.UploadAsync(path, "empty.pdf", content: []).InvalidFieldsAsync()).Must()
            .BeSequenceEqual(["File"]);
        await manager.UploadAsync(path, FakeMediaHandlerService.FileNameThatFailsToUpload)
            .MessageAsync(400, "Document upload failed.");

        (await manager.GetAsync(path).JsonAsync(200)).Ids().Must().BeEmpty();
    }

    [Theory]
    [InlineData("manager")]
    [InlineData("owner")]
    [InlineData("tenant")]
    public async Task FacilityIssuesAreVisibleToEveryoneConnectedToIt(string role)
    {
        var scenario = await CreateScenarioAsync();
        var issueId = await ReportIssueAsync(scenario.Tenant, scenario.FacilityId);

        var issues = await scenario[role].GetAsync($"/api/facilities/{scenario.FacilityId}/issues").JsonAsync(200);

        issues.Ids().Must().BeSequenceEqual([issueId]);
    }

    private Task<string> ExternalIdAsync(Guid documentId) =>
        WithDatabase(db => db.Documents.Where(x => x.Id == documentId).Select(x => x.ExternalId).SingleAsync());
}
