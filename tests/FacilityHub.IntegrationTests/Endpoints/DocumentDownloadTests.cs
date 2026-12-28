using FacilityHub.IntegrationTests.Infrastructure;

namespace FacilityHub.IntegrationTests.Endpoints;

public class DocumentDownloadTests(ApiFixture api) : IntegrationTest(api)
{
    [Theory]
    [InlineData("manager")]
    [InlineData("owner")]
    public async Task ManagerAndOwnerCanDownloadFacilityDocuments(string role)
    {
        var scenario = await CreateScenarioAsync();
        byte[] content = [4, 5, 6, 7];
        var uploaded = await scenario.Manager
            .UploadAsync($"/api/facilities/{scenario.FacilityId}/documents", "lease.pdf", "TenancyAgreement", content)
            .JsonAsync(201);

        uploaded.Text("url").Must().Be(
            $"/api/facilities/{scenario.FacilityId}/documents/{uploaded.Id()}/content");

        var downloaded = await scenario[role]
            .GetAsync($"/api/facilities/{scenario.FacilityId}/documents/{uploaded.Id()}/content");

        downloaded.StatusCode.Must().Be(System.Net.HttpStatusCode.OK);
        (await downloaded.Content.ReadAsByteArrayAsync()).Must().BeSequenceEqual(content);
    }

    [Fact]
    public async Task TenantAndStrangerCannotDownloadFacilityDocuments()
    {
        var scenario = await CreateScenarioAsync();
        var uploaded = await scenario.Manager
            .UploadAsync($"/api/facilities/{scenario.FacilityId}/documents", "lease.pdf").JsonAsync(201);
        var path = $"/api/facilities/{scenario.FacilityId}/documents/{uploaded.Id()}/content";

        await scenario.Tenant.GetAsync(path).MessageAsync(404, "Document not found");
        await scenario.Stranger.GetAsync(path).MessageAsync(404, "Document not found");
    }

    [Theory]
    [InlineData("manager")]
    [InlineData("owner")]
    [InlineData("tenant")]
    public async Task PeopleConnectedToAnIssueCanDownloadItsDocuments(string role)
    {
        var scenario = await CreateScenarioAsync();
        var issueId = await ReportIssueAsync(scenario.Tenant, scenario.FacilityId);
        byte[] content = [1, 3, 5];
        var uploaded = await scenario.Tenant
            .UploadAsync($"/api/issues/{issueId}/documents", "leak.jpg", "IssueEvidence", content)
            .JsonAsync(201);

        uploaded.Text("url").Must().Be($"/api/issues/{issueId}/documents/{uploaded.Id()}/content");

        var downloaded = await scenario[role].GetAsync($"/api/issues/{issueId}/documents/{uploaded.Id()}/content");

        downloaded.StatusCode.Must().Be(System.Net.HttpStatusCode.OK);
        (await downloaded.Content.ReadAsByteArrayAsync()).Must().BeSequenceEqual(content);
    }

    [Fact]
    public async Task StrangerCannotDownloadIssueDocuments()
    {
        var scenario = await CreateScenarioAsync();
        var issueId = await ReportIssueAsync(scenario.Tenant, scenario.FacilityId);
        var uploaded = await scenario.Tenant
            .UploadAsync($"/api/issues/{issueId}/documents", "leak.jpg").JsonAsync(201);

        await scenario.Stranger.GetAsync($"/api/issues/{issueId}/documents/{uploaded.Id()}/content")
            .MessageAsync(404, "Document not found");
    }

    [Fact]
    public async Task DocumentCannotBeDownloadedThroughAnotherFacilityOrIssue()
    {
        var scenario = await CreateScenarioAsync();
        var otherFacilityId = await CreateFacilityAsync(scenario.Manager, "Other Court");
        var facilityDocument = await scenario.Manager
            .UploadAsync($"/api/facilities/{scenario.FacilityId}/documents", "lease.pdf").JsonAsync(201);
        var issueId = await ReportIssueAsync(scenario.Tenant, scenario.FacilityId);
        var otherIssueId = await ReportIssueAsync(scenario.Tenant, scenario.FacilityId);
        var issueDocument = await scenario.Tenant
            .UploadAsync($"/api/issues/{issueId}/documents", "leak.jpg").JsonAsync(201);

        await scenario.Manager
            .GetAsync($"/api/facilities/{otherFacilityId}/documents/{facilityDocument.Id()}/content")
            .StatusAsync(404);
        await scenario.Manager
            .GetAsync($"/api/issues/{otherIssueId}/documents/{issueDocument.Id()}/content")
            .StatusAsync(404);
    }
}
