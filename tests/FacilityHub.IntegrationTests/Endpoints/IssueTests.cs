using FacilityHub.Enums;
using FacilityHub.IntegrationTests.Infrastructure;

namespace FacilityHub.IntegrationTests.Endpoints;

public class IssueTests(ApiFixture api) : IntegrationTest(api)
{
    [Fact]
    public async Task Issue_goes_from_report_to_closure()
    {
        var scenario = await CreateScenarioAsync();

        var reported = await scenario.Tenant.PostAsync("/api/issues/report", IssueRequest(scenario.FacilityId))
            .JsonAsync(201);
        var path = $"/api/issues/{reported.Id()}";
        Assert.Equal("Filed", reported.Text("status"));
        Assert.Equal(scenario.FacilityId, reported.GetProperty("facilityId").GetGuid());
        Assert.Equal(scenario.Tenant.Id, reported.GetProperty("filerUserId").GetGuid());

        var validated = await scenario.Manager.PatchAsync($"{path}/validate", new { notes = "Seen" }).JsonAsync(200);
        Assert.Equal("Validated", validated.Text("status"));

        var scheduled = await scenario.Owner.PatchAsync($"{path}/schedule-repair",
            new { notes = "Booked", repairerName = "Bob", repairerPhoneNumber = "0900" }).JsonAsync(200);
        Assert.Equal("RepairScheduled", scheduled.Text("status"));

        var repaired = await scenario.Manager.PatchAsync($"{path}/mark-as-repaired", new { notes = "Done" })
            .JsonAsync(200);
        Assert.Equal("Repaired", repaired.Text("status"));

        await scenario.Tenant.PatchAsync($"{path}/close").StatusAsync(200);

        var closed = await scenario.Manager.GetAsync(path).JsonAsync(200);
        Assert.Equal("Closed", closed.Text("status"));
        Assert.Equal("Bob", closed.GetProperty("repairer").Text("name"));
        Assert.Equal("0900", closed.GetProperty("repairer").Text("phoneNumber"));
        Assert.Equal("Tara Tenant", closed.Text("filerName"));
        Assert.Equal(new DateTimeOffset(2024, 3, 1, 8, 30, 0, TimeSpan.Zero),
            closed.GetProperty("occurredAt").GetDateTimeOffset());
    }

    [Fact]
    public async Task Known_defect_only_the_first_log_entry_is_saved()
    {
        // Entity Framework does not notice entries added to the log of an issue that was loaded from the database.
        var scenario = await CreateScenarioAsync();
        var path = $"/api/issues/{await ReportIssueAsync(scenario.Tenant, scenario.FacilityId)}";
        await scenario.Manager.PatchAsync($"{path}/validate", new { notes = "Seen" }).StatusAsync(200);
        await scenario.Manager.PatchAsync($"{path}/schedule-repair", new { }).StatusAsync(200);

        var log = await scenario.Tenant.GetAsync($"{path}/logs").JsonAsync(200);

        var entry = Assert.Single(log.EnumerateArray());
        Assert.Equal("Filed", entry.Text("transitionedTo"));
        Assert.Equal(DateTimeOffset.UtcNow, entry.GetProperty("loggedAt").GetDateTimeOffset(),
            TimeSpan.FromMinutes(1));
    }

    [Theory]
    [InlineData("manager")]
    [InlineData("owner")]
    [InlineData("stranger")]
    public async Task Only_the_tenant_can_report_an_issue(string role)
    {
        var scenario = await CreateScenarioAsync();

        await scenario[role].PostAsync("/api/issues/report", IssueRequest(scenario.FacilityId))
            .MessageAsync(403, "You cannot report issues on this facility");
    }

    [Fact]
    public async Task Report_is_validated()
    {
        var tenant = await RegisterAsync();

        var invalidFields = await tenant.PostAsync("/api/issues/report", new
        {
            facilityId = Guid.Empty,
            occurredAt = DateTimeOffset.UtcNow.AddDays(1),
            description = "",
            location = ""
        }).InvalidFieldsAsync();

        Assert.Equal(["Description", "FacilityId", "Location", "OccurredAt"], invalidFields);
    }

    [Theory]
    [InlineData("manager")]
    [InlineData("owner")]
    [InlineData("tenant")]
    public async Task Everyone_connected_to_an_issue_can_see_it(string role)
    {
        var scenario = await CreateScenarioAsync();
        var issueId = await ReportIssueAsync(scenario.Tenant, scenario.FacilityId);

        await scenario[role].GetAsync($"/api/issues/{issueId}").StatusAsync(200);
        await scenario[role].GetAsync($"/api/issues/{issueId}/logs").StatusAsync(200);
        Assert.Equal([issueId], (await scenario[role].GetAsync("/api/issues").JsonAsync(200)).Ids());
    }

    [Fact]
    public async Task Stranger_cannot_see_or_change_an_issue()
    {
        var scenario = await CreateScenarioAsync();
        var issueId = await ReportIssueAsync(scenario.Tenant, scenario.FacilityId);
        var path = $"/api/issues/{issueId}";
        await scenario.Tenant.UploadAsync($"{path}/documents", "leak.jpg").StatusAsync(201);

        Assert.Empty((await scenario.Stranger.GetAsync("/api/issues").JsonAsync(200)).Ids());
        Assert.Empty((await scenario.Stranger.GetAsync($"{path}/documents").JsonAsync(200)).Ids());
        await scenario.Stranger.GetAsync(path).MessageAsync(404, "Issue not found");
        await scenario.Stranger.GetAsync($"{path}/logs").StatusAsync(404);
        await scenario.Stranger.UploadAsync($"{path}/documents", "leak.jpg").StatusAsync(404);
        foreach (var action in new[]
                     { "validate", "schedule-repair", "mark-as-duplicate", "mark-as-repaired", "close" })
            await scenario.Stranger.PatchAsync($"{path}/{action}", new { }).StatusAsync(404);

        Assert.Equal(IssueStatus.Filed, await IssueStatusAsync(issueId));
    }

    [Fact]
    public async Task Transitions_out_of_order_are_rejected()
    {
        var scenario = await CreateScenarioAsync();
        var issueId = await ReportIssueAsync(scenario.Tenant, scenario.FacilityId);
        var path = $"/api/issues/{issueId}";

        await scenario.Manager.PatchAsync($"{path}/mark-as-repaired", new { })
            .MessageAsync(400, "Issue cannot be marked as repaired");
        await scenario.Tenant.PatchAsync($"{path}/close").MessageAsync(400, "Issue cannot be closed/resolved");
        await scenario.Manager.PatchAsync($"{path}/schedule-repair", new { })
            .MessageAsync(400, "Issue cannot be scheduled for repair");
        Assert.Equal(IssueStatus.Filed, await IssueStatusAsync(issueId));

        await scenario.Manager.PatchAsync($"{path}/mark-as-duplicate", new { }).StatusAsync(200);
        await scenario.Manager.PatchAsync($"{path}/mark-as-duplicate", new { })
            .MessageAsync(400, "Issue cannot be marked as a duplicate");
        await scenario.Manager.PatchAsync($"{path}/validate", new { })
            .MessageAsync(400, "Issue cannot be validated");
        await scenario.Manager.PatchAsync($"{path}/schedule-repair", new { })
            .MessageAsync(400, "Issue cannot be scheduled for repair");
        Assert.Equal(IssueStatus.Duplicate, await IssueStatusAsync(issueId));
    }

    [Fact]
    public async Task Manager_cannot_close_a_repaired_issue()
    {
        var scenario = await CreateScenarioAsync();
        var path = $"/api/issues/{await ReportIssueAsync(scenario.Tenant, scenario.FacilityId)}";
        await scenario.Manager.PatchAsync($"{path}/validate", new { }).StatusAsync(200);
        await scenario.Manager.PatchAsync($"{path}/schedule-repair", new { }).StatusAsync(200);
        await scenario.Manager.PatchAsync($"{path}/mark-as-repaired", new { }).StatusAsync(200);

        await scenario.Manager.PatchAsync($"{path}/close").StatusAsync(400);
        await scenario.Tenant.PatchAsync($"{path}/close").StatusAsync(200);
    }

    [Fact]
    public async Task Repair_can_be_scheduled_only_after_the_issue_is_validated()
    {
        var scenario = await CreateScenarioAsync();
        var issueId = await ReportIssueAsync(scenario.Tenant, scenario.FacilityId);
        var path = $"/api/issues/{issueId}";

        await scenario.Manager.PatchAsync($"{path}/schedule-repair", new { })
            .MessageAsync(400, "Issue cannot be scheduled for repair");
        Assert.Equal(IssueStatus.Filed, await IssueStatusAsync(issueId));

        await scenario.Manager.PatchAsync($"{path}/validate", new { }).StatusAsync(200);
        await scenario.Manager.PatchAsync($"{path}/schedule-repair",
            new { notes = "Booked", repairerName = "Bob", repairerPhoneNumber = "0900" }).StatusAsync(200);
        Assert.Equal(IssueStatus.RepairScheduled, await IssueStatusAsync(issueId));

        await scenario.Manager.PatchAsync($"{path}/schedule-repair", new { })
            .MessageAsync(400, "Issue cannot be scheduled for repair");
        Assert.Equal(IssueStatus.RepairScheduled, await IssueStatusAsync(issueId));
    }

    [Fact]
    public async Task Tenant_cannot_take_an_issue_through_manager_steps()
    {
        var scenario = await CreateScenarioAsync();
        var issueId = await ReportIssueAsync(scenario.Tenant, scenario.FacilityId);
        var path = $"/api/issues/{issueId}";

        foreach (var action in new[] { "validate", "schedule-repair", "mark-as-repaired" })
            await scenario.Tenant.PatchAsync($"{path}/{action}", new { })
                .MessageAsync(403, "You cannot manage this issue");

        Assert.Equal(IssueStatus.Filed, await IssueStatusAsync(issueId));

        await scenario.Manager.PatchAsync($"{path}/validate", new { }).StatusAsync(200);
        await scenario.Manager.PatchAsync($"{path}/schedule-repair", new { }).StatusAsync(200);
        await scenario.Manager.PatchAsync($"{path}/mark-as-repaired", new { }).StatusAsync(200);
        await scenario.Tenant.PatchAsync($"{path}/close").StatusAsync(200);
        Assert.Equal(IssueStatus.Closed, await IssueStatusAsync(issueId));
    }

    [Fact]
    public async Task Tenant_cannot_mark_an_issue_as_duplicate()
    {
        var scenario = await CreateScenarioAsync();
        var issueId = await ReportIssueAsync(scenario.Tenant, scenario.FacilityId);

        await scenario.Tenant.PatchAsync($"/api/issues/{issueId}/mark-as-duplicate", new { })
            .MessageAsync(403, "You cannot manage this issue");

        Assert.Equal(IssueStatus.Filed, await IssueStatusAsync(issueId));
    }

    [Fact]
    public async Task Evidence_can_be_uploaded_by_the_tenant_and_deleted_by_the_manager()
    {
        var scenario = await CreateScenarioAsync();
        var path = $"/api/issues/{await ReportIssueAsync(scenario.Tenant, scenario.FacilityId)}/documents";

        var uploaded = await scenario.Tenant.UploadAsync(path, "leak.jpg", "IssueEvidence").JsonAsync(201);

        Assert.Equal("IssueEvidence", uploaded.Text("type"));
        Assert.Equal("Tara Tenant", uploaded.Text("createdBy"));
        Assert.Equal([uploaded.Id()], (await scenario.Manager.GetAsync(path).JsonAsync(200)).Ids());

        await scenario.Stranger.DeleteAsync($"{path}/{uploaded.Id()}").MessageAsync(404, "Document not found");
        await scenario.Manager.DeleteAsync($"{path}/{uploaded.Id()}").StatusAsync(200);

        Assert.Empty((await scenario.Tenant.GetAsync(path).JsonAsync(200)).Ids());
    }

    [Fact]
    public async Task Evidence_upload_rejects_unsupported_files_and_reports_storage_failures()
    {
        var scenario = await CreateScenarioAsync();
        var path = $"/api/issues/{await ReportIssueAsync(scenario.Tenant, scenario.FacilityId)}/documents";

        Assert.Equal(["File"], await scenario.Tenant.UploadAsync(path, "lease.docx").InvalidFieldsAsync());
        await scenario.Tenant.UploadAsync(path, FakeMediaHandlerService.FileNameThatFailsToUpload)
            .MessageAsync(400, "Document upload failed.");
    }

    [Fact]
    public async Task Changing_an_issue_is_forbidden_when_the_account_no_longer_exists()
    {
        var user = await RegisterDeletedUserAsync();
        var path = $"/api/issues/{Guid.NewGuid()}";

        await user.GetAsync($"{path}/logs").StatusAsync(403);
        await user.UploadAsync($"{path}/documents", "leak.jpg").StatusAsync(403);
        foreach (var action in new[]
                     { "validate", "schedule-repair", "mark-as-duplicate", "mark-as-repaired", "close" })
            await user.PatchAsync($"{path}/{action}", new { }).StatusAsync(403);
    }
}
