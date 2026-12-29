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

    [Theory]
    [InlineData("manager", false, true)]
    [InlineData("owner", true, false)]
    [InlineData("tenant", false, false)]
    public async Task FacilityDetailsIncludeTheCallersRoleAndThePeopleOnTheFacility(string role, bool isOwner,
        bool isManager)
    {
        var scenario = await CreateScenarioAsync();

        var facility = await scenario[role].GetAsync($"/api/facilities/{scenario.FacilityId}").JsonAsync(200);

        facility.GetProperty("isOwner").GetBoolean().Must().Be(isOwner);
        facility.GetProperty("isManager").GetBoolean().Must().Be(isManager);
        facility.GetProperty("isArchived").GetBoolean().Must().BeFalse();
        facility.GetProperty("owners").EnumerateArray().Select(x => x.Id()).ToArray().Must()
            .BeSequenceEqual([scenario.Owner.Id]);
        facility.GetProperty("managers").EnumerateArray().Select(x => x.Id()).ToArray().Must()
            .BeSequenceEqual([scenario.Manager.Id]);
    }

    [Theory]
    [InlineData("manager")]
    [InlineData("owner")]
    public async Task ManagerAndOwnerCanEditTheFacility(string role)
    {
        var scenario = await CreateScenarioAsync();

        var updated = await scenario[role].PutAsync($"/api/facilities/{scenario.FacilityId}", new
        {
            name = "Cedar Court",
            address = "2 Marina Road",
            location = new { longitude = 3.5, latitude = 6.6 }
        }).JsonAsync(200);

        updated.Text("name").Must().Be("Cedar Court");
        updated.Text("address").Must().Be("2 Marina Road");
        updated.GetProperty("location").GetProperty("longitude").GetDouble().Must().Be(3.5);
        updated.GetProperty("location").GetProperty("latitude").GetDouble().Must().Be(6.6);

        var loaded = await scenario.Manager.GetAsync($"/api/facilities/{scenario.FacilityId}").JsonAsync(200);
        loaded.Text("name").Must().Be("Cedar Court");
        loaded.Text("address").Must().Be("2 Marina Road");
    }

    [Fact]
    public async Task EditingAFacilityValidatesTheNameAddressAndLocation()
    {
        var manager = await RegisterAsync();
        var facilityId = await CreateFacilityAsync(manager);

        var invalidFields = await manager.PutAsync($"/api/facilities/{facilityId}",
            new { name = "", address = "", location = new { longitude = 200, latitude = 100 } }).InvalidFieldsAsync();

        invalidFields.Must().BeSequenceEqual(["Address", "Location.Latitude", "Location.Longitude", "Name"]);
    }

    [Theory]
    [InlineData("tenant", 403, "You cannot update this facility")]
    [InlineData("stranger", 404, "Facility not found")]
    public async Task TenantAndStrangerCannotEditAFacility(string role, int status, string message)
    {
        var scenario = await CreateScenarioAsync();

        await scenario[role].PutAsync($"/api/facilities/{scenario.FacilityId}",
            new { name = "Cedar Court", address = "2 Marina Road" }).MessageAsync(status, message);

        (await scenario.Manager.GetAsync($"/api/facilities/{scenario.FacilityId}").JsonAsync(200)).Text("name")
            .Must().Be("Palm Court");
    }

    [Fact]
    public async Task OwnerCanArchiveAFacilityAndKeepItsHistory()
    {
        var scenario = await CreateScenarioAsync();
        await scenario.Manager.UploadAsync($"/api/facilities/{scenario.FacilityId}/documents", "lease.pdf")
            .StatusAsync(201);
        var issueId = await ReportIssueAsync(scenario.Tenant, scenario.FacilityId);

        var archived = await scenario.Owner.PostAsync($"/api/facilities/{scenario.FacilityId}/archive").JsonAsync(200);

        archived.GetProperty("isArchived").GetBoolean().Must().BeTrue();
        (await scenario.Owner.GetAsync("/api/facilities").JsonAsync(200)).ItemIds().Must().BeEmpty();
        (await scenario.Manager.GetAsync("/api/facilities").JsonAsync(200)).ItemIds().Must().BeEmpty();
        (await scenario.Tenant.GetAsync("/api/facilities").JsonAsync(200)).ItemIds().Must().BeEmpty();
        (await scenario.Owner.GetAsync($"/api/facilities/{scenario.FacilityId}").JsonAsync(200))
            .GetProperty("isArchived").GetBoolean().Must().BeTrue();
        (await scenario.Manager.GetAsync($"/api/facilities/{scenario.FacilityId}/documents").JsonAsync(200)).Ids()
            .Must().HaveCount(1);
        (await scenario.Owner.GetAsync($"/api/issues/{issueId}").JsonAsync(200)).Id().Must().Be(issueId);
        (await scenario.Tenant.GetAsync($"/api/facilities/{scenario.FacilityId}/issues").JsonAsync(200)).Ids()
            .Must().BeSequenceEqual([issueId]);
        (await scenario.Owner.GetAsync("/api/statistics").JsonAsync(200)).GetProperty("facilitiesOwned").GetInt32()
            .Must().Be(0);
        await scenario.Owner.PostAsync($"/api/facilities/{scenario.FacilityId}/archive")
            .MessageAsync(400, "This facility is already archived");
        await scenario.Owner.PutAsync($"/api/facilities/{scenario.FacilityId}",
            new { name = "Cedar Court", address = "2 Marina Road" })
            .MessageAsync(400, "This facility is archived");
        await scenario.Owner.DeleteAsync($"/api/facilities/{scenario.FacilityId}/managers/{scenario.Manager.Id}")
            .MessageAsync(400, "This facility is archived");
    }

    [Fact]
    public async Task ManagerCannotArchiveAFacilityThatHasAnOwner()
    {
        var scenario = await CreateScenarioAsync();

        await scenario.Manager.PostAsync($"/api/facilities/{scenario.FacilityId}/archive")
            .MessageAsync(403, "You cannot archive this facility");

        (await scenario.Owner.GetAsync("/api/facilities").JsonAsync(200)).ItemIds()
            .Must().BeSequenceEqual([scenario.FacilityId]);
    }

    [Fact]
    public async Task ArchiveFailsClearlyWhenTheFacilityHasNoOwner()
    {
        var manager = await RegisterAsync();
        var facilityId = await CreateFacilityAsync(manager);

        await manager.PostAsync($"/api/facilities/{facilityId}/archive").MessageAsync(403,
            "This facility has no owner. Invite an owner before you can archive this facility.");

        (await manager.GetAsync("/api/facilities").JsonAsync(200)).ItemIds().Must().BeSequenceEqual([facilityId]);
    }

    [Theory]
    [InlineData("tenant", 403, "You cannot archive this facility")]
    [InlineData("stranger", 404, "Facility not found")]
    public async Task TenantAndStrangerCannotArchiveAFacility(string role, int status, string message)
    {
        var scenario = await CreateScenarioAsync();

        await scenario[role].PostAsync($"/api/facilities/{scenario.FacilityId}/archive")
            .MessageAsync(status, message);

        (await scenario.Owner.GetAsync("/api/facilities").JsonAsync(200)).ItemIds()
            .Must().BeSequenceEqual([scenario.FacilityId]);
    }

    [Theory]
    [InlineData("manager")]
    [InlineData("owner")]
    public async Task ManagerAndOwnerCanRemoveAManager(string role)
    {
        var scenario = await CreateScenarioAsync();
        var otherManager = await RegisterAsync("Mo", "Manager");
        await AddManagerAsync(scenario.Manager, scenario.FacilityId, otherManager);

        await scenario[role]
            .DeleteAsync($"/api/facilities/{scenario.FacilityId}/managers/{otherManager.Id}")
            .MessageAsync(200, "Manager removed successfully");

        await otherManager.GetAsync($"/api/facilities/{scenario.FacilityId}")
            .MessageAsync(404, "Facility not found");
        (await scenario.Owner.GetAsync($"/api/facilities/{scenario.FacilityId}").JsonAsync(200))
            .GetProperty("managers").EnumerateArray().Select(x => x.Id()).ToArray().Must()
            .BeSequenceEqual([scenario.Manager.Id]);
    }

    [Theory]
    [InlineData("tenant", 403, "You cannot remove managers from this facility")]
    [InlineData("stranger", 404, "Facility not found")]
    public async Task TenantAndStrangerCannotRemoveAManager(string role, int status, string message)
    {
        var scenario = await CreateScenarioAsync();

        await scenario[role]
            .DeleteAsync($"/api/facilities/{scenario.FacilityId}/managers/{scenario.Manager.Id}")
            .MessageAsync(status, message);

        await scenario.Manager.GetAsync($"/api/facilities/{scenario.FacilityId}").StatusAsync(200);
    }

    [Fact]
    public async Task OwnerCanRemoveAnotherOwnerButNotTheLastOwner()
    {
        var scenario = await CreateScenarioAsync();
        var otherOwner = await RegisterAsync("Ada", "Owner");
        await AddOwnerAsync(scenario.Manager, scenario.FacilityId, otherOwner);

        await scenario.Owner.DeleteAsync($"/api/facilities/{scenario.FacilityId}/owners/{otherOwner.Id}")
            .MessageAsync(200, "Owner removed successfully");
        await otherOwner.GetAsync($"/api/facilities/{scenario.FacilityId}")
            .MessageAsync(404, "Facility not found");

        await scenario.Owner.DeleteAsync($"/api/facilities/{scenario.FacilityId}/owners/{scenario.Owner.Id}")
            .MessageAsync(400, "A facility must have at least one owner");
        await scenario.Owner.GetAsync($"/api/facilities/{scenario.FacilityId}").StatusAsync(200);
    }

    [Fact]
    public async Task OwnerCanDemoteAnotherOwnerToManager()
    {
        var scenario = await CreateScenarioAsync();
        var otherOwner = await RegisterAsync("Ada", "Owner");
        await AddOwnerAsync(scenario.Manager, scenario.FacilityId, otherOwner);

        var demoted = await scenario.Owner
            .PostAsync($"/api/facilities/{scenario.FacilityId}/owners/{otherOwner.Id}/demote").JsonAsync(200);

        demoted.GetProperty("owners").EnumerateArray().Select(x => x.Id()).ToArray().Must()
            .BeSequenceEqual([scenario.Owner.Id]);
        var managerIds = demoted.GetProperty("managers").EnumerateArray().Select(x => x.Id()).ToArray();
        managerIds.Must().HaveCount(2);
        managerIds.Must().Contain(scenario.Manager.Id);
        managerIds.Must().Contain(otherOwner.Id);

        var asManager = await otherOwner.GetAsync($"/api/facilities/{scenario.FacilityId}").JsonAsync(200);
        asManager.GetProperty("isOwner").GetBoolean().Must().BeFalse();
        asManager.GetProperty("isManager").GetBoolean().Must().BeTrue();
        await otherOwner.PostAsync($"/api/facilities/{scenario.FacilityId}/archive")
            .MessageAsync(403, "You cannot archive this facility");
    }

    [Fact]
    public async Task LastOwnerCannotBeDemoted()
    {
        var scenario = await CreateScenarioAsync();

        await scenario.Owner.PostAsync($"/api/facilities/{scenario.FacilityId}/owners/{scenario.Owner.Id}/demote")
            .MessageAsync(400, "A facility must have at least one owner");

        (await scenario.Owner.GetAsync($"/api/facilities/{scenario.FacilityId}").JsonAsync(200))
            .GetProperty("isOwner").GetBoolean().Must().BeTrue();
    }

    [Theory]
    [InlineData("manager")]
    [InlineData("tenant")]
    public async Task ManagerAndTenantCannotRemoveOrDemoteAnOwner(string role)
    {
        var scenario = await CreateScenarioAsync();
        var otherOwner = await RegisterAsync("Ada", "Owner");
        await AddOwnerAsync(scenario.Manager, scenario.FacilityId, otherOwner);

        await scenario[role].DeleteAsync($"/api/facilities/{scenario.FacilityId}/owners/{otherOwner.Id}")
            .MessageAsync(403, "You cannot remove an owner from this facility");
        await scenario[role].PostAsync($"/api/facilities/{scenario.FacilityId}/owners/{otherOwner.Id}/demote")
            .MessageAsync(403, "You cannot demote an owner of this facility");

        await otherOwner.GetAsync($"/api/facilities/{scenario.FacilityId}").StatusAsync(200);
    }

    [Fact]
    public async Task StrangerCannotRemoveOrDemoteAnOwner()
    {
        var scenario = await CreateScenarioAsync();

        await scenario.Stranger.DeleteAsync($"/api/facilities/{scenario.FacilityId}/owners/{scenario.Owner.Id}")
            .MessageAsync(404, "Facility not found");
        await scenario.Stranger.PostAsync($"/api/facilities/{scenario.FacilityId}/owners/{scenario.Owner.Id}/demote")
            .MessageAsync(404, "Facility not found");
    }

    [Fact]
    public async Task OwnerRemovalFailsClearlyWhenTheFacilityHasNoOwner()
    {
        var manager = await RegisterAsync();
        var facilityId = await CreateFacilityAsync(manager);

        await manager.DeleteAsync($"/api/facilities/{facilityId}/owners/{manager.Id}").MessageAsync(403,
            "This facility has no owner. Invite an owner before you can remove an owner from this facility.");
        await manager.PostAsync($"/api/facilities/{facilityId}/owners/{manager.Id}/demote").MessageAsync(403,
            "This facility has no owner. Invite an owner before you can demote an owner of this facility.");
    }

    private Task<string> ExternalIdAsync(Guid documentId) =>
        WithDatabase(db => db.Documents.Where(x => x.Id == documentId).Select(x => x.ExternalId).SingleAsync());
}
