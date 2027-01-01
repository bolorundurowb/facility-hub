using FacilityHub.IntegrationTests.Infrastructure;

namespace FacilityHub.IntegrationTests.Endpoints;

public class ContractorTests(ApiFixture api) : IntegrationTest(api)
{
    [Fact]
    public async Task ContractorDirectoryIsPrivateAndCanBeManaged()
    {
        var owner = await RegisterAsync();
        var other = await RegisterAsync();
        var request = new { name = "  Adebayo Plumbing  ", phoneNumber = "0800", emailAddress = "TEAM@example.com", trade = "Plumbing", notes = "Weekdays" };
        var created = await owner.PostAsync("/api/contractors", request).JsonAsync(201);
        var path = $"/api/contractors/{created.Id()}";
        created.Text("name").Must().Be("Adebayo Plumbing");
        created.Text("emailAddress").Must().Be("team@example.com");

        var others = await other.GetAsync("/api/contractors").JsonAsync(200);
        others.GetArrayLength().Must().Be(0);
        await other.PutAsync(path, request).StatusAsync(404);
        await other.PatchAsync($"{path}/archive", new { }).StatusAsync(404);

        var updated = await owner.PutAsync(path, new { request.name, phoneNumber = "0900", request.trade }).JsonAsync(200);
        updated.Text("phoneNumber").Must().Be("0900");

        await owner.PatchAsync($"{path}/archive", new { }).StatusAsync(200);
        var directory = await owner.GetAsync("/api/contractors").JsonAsync(200);
        directory.GetArrayLength().Must().Be(1);
        directory[0].GetProperty("archived").GetBoolean().Must().BeTrue();
        await owner.PutAsync(path, request).StatusAsync(404);
    }

    [Fact]
    public async Task SchedulingUsesPrivateActiveContractorAndKeepsContactSnapshot()
    {
        var scenario = await CreateScenarioAsync();
        var contractor = await scenario.Manager.PostAsync("/api/contractors",
            new { name = "Adebayo Plumbing", phoneNumber = "0800", emailAddress = "plumbing@example.com", trade = "Plumbing" }).JsonAsync(201);
        var contractorId = contractor.Id();
        var path = $"/api/issues/{await ReportIssueAsync(scenario.Tenant, scenario.FacilityId)}";
        await scenario.Manager.PatchAsync($"{path}/validate", new { }).StatusAsync(200);
        await scenario.Owner.PatchAsync($"{path}/schedule-repair", new { contractorId }).StatusAsync(404);
        await scenario.Manager.PatchAsync($"{path}/schedule-repair", new { contractorId, repairerName = "Wrong" }).StatusAsync(200);
        await scenario.Manager.PutAsync($"/api/contractors/{contractorId}",
            new { name = "New name", phoneNumber = "0900", trade = "Plumbing" }).StatusAsync(200);
        await scenario.Manager.PatchAsync($"/api/contractors/{contractorId}/archive", new { }).StatusAsync(200);

        var issue = await scenario.Manager.GetAsync(path).JsonAsync(200);
        issue.GetProperty("repairer").Text("name").Must().Be("Adebayo Plumbing");
        issue.GetProperty("repairer").Text("phoneNumber").Must().Be("0800");
        issue.GetProperty("repairer").Text("emailAddress").Must().Be("plumbing@example.com");
        issue.GetProperty("repairer").Text("trade").Must().Be("Plumbing");
        issue.GetProperty("repairer").GetProperty("contractorId").GetGuid().Must().Be(contractorId);

        var second = $"/api/issues/{await ReportIssueAsync(scenario.Tenant, scenario.FacilityId)}";
        await scenario.Manager.PatchAsync($"{second}/validate", new { }).StatusAsync(200);
        await scenario.Manager.PatchAsync($"{second}/schedule-repair", new { contractorId }).StatusAsync(404);
    }

    [Fact]
    public async Task InvalidContractorReturnsValidationFailure()
    {
        var owner = await RegisterAsync();
        await owner.PostAsync("/api/contractors", new { name = " ", phoneNumber = "", trade = "Plumbing" }).StatusAsync(412);
    }
}
