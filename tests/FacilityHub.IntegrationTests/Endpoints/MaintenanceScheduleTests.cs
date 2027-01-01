using FacilityHub.IntegrationTests.Infrastructure;
using FacilityHub.Services.Implementations;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace FacilityHub.IntegrationTests.Endpoints;

public class MaintenanceScheduleTests(ApiFixture api) : IntegrationTest(api)
{
    [Fact]
    public async Task DueOccurrencesGenerateOnceAndClosingAdvancesTheSchedule()
    {
        var scenario = await CreateScenarioAsync();
        var path = $"/api/facilities/{scenario.FacilityId}/maintenance-schedules";
        var due = new DateOnly(2035, 1, 31);
        var schedule = await scenario.Owner.PostAsync(path, Request(due)).JsonAsync(201);
        var id = schedule.Id();
        schedule.Text("nextDueDate").Must().Be("2035-01-31");

        await RunAsync(due.AddDays(-1));
        (await CountIssues(id)).Must().Be(0);
        await Task.WhenAll(RunAsync(due), RunAsync(due));
        await RunAsync(due.AddDays(1));
        (await CountIssues(id)).Must().Be(1);

        var issueId = await WithDatabase(db => db.Issues.Where(x => x.MaintenanceScheduleId == id)
            .Select(x => x.Id).SingleAsync());
        var issuePath = $"/api/issues/{issueId}";
        var issue = await scenario.Manager.GetAsync(issuePath).JsonAsync(200);
        issue.Text("maintenanceDueDate").Must().Be("2035-01-31");
        issue.GetProperty("maintenanceScheduleId").GetGuid().Must().Be(id);
        issue.Text("description").Must().Be("Inspect boiler");
        issue.Text("category").Must().Be("HeatingAndCooling");
        issue.Text("priority").Must().Be("High");
        await scenario.Tenant.GetAsync(issuePath).StatusAsync(404);
        await scenario.Manager.PatchAsync($"{issuePath}/validate", new { }).StatusAsync(200);
        await scenario.Manager.PatchAsync($"{issuePath}/schedule-repair", new { }).StatusAsync(200);
        await scenario.Manager.PatchAsync($"{issuePath}/mark-as-repaired", new { }).StatusAsync(200);
        await scenario.Manager.PatchAsync($"{issuePath}/close").StatusAsync(200);

        var listed = await scenario.Manager.GetAsync(path).JsonAsync(200);
        listed.EnumerateArray().Single().Text("nextDueDate").Must().Be("2035-02-28");
        await RunAsync(new DateOnly(2035, 2, 28));
        (await CountIssues(id)).Must().Be(2);
        var nextId = await WithDatabase(db => db.Issues.Where(x => x.MaintenanceScheduleId == id
            && x.Id != issueId).Select(x => x.Id).SingleAsync());
        await scenario.Manager.PatchAsync($"/api/issues/{nextId}/mark-as-duplicate", new { }).StatusAsync(200);
        listed = await scenario.Owner.GetAsync(path).JsonAsync(200);
        listed.EnumerateArray().Single().Text("nextDueDate").Must().Be("2035-03-31");
    }

    [Fact]
    public async Task PermissionsPauseResumeAndDeleteControlGeneration()
    {
        var scenario = await CreateScenarioAsync();
        var path = $"/api/facilities/{scenario.FacilityId}/maintenance-schedules";
        var due = new DateOnly(2036, 1, 1);
        foreach (var user in new[] { scenario.Tenant, scenario.Stranger })
        {
            await user.GetAsync(path).StatusAsync(404);
            await user.PostAsync(path, Request(due)).StatusAsync(404);
        }

        await scenario.Manager.PostAsync(path, Request(due, 0)).StatusAsync(412);
        var id = (await scenario.Manager.PostAsync(path, Request(due)).JsonAsync(201)).Id();
        var itemPath = $"{path}/{id}";
        await scenario.Tenant.PatchAsync(itemPath, new { isPaused = true }).StatusAsync(404);
        await scenario.Stranger.DeleteAsync(itemPath).StatusAsync(404);
        await scenario.Owner.PatchAsync(itemPath, new { isPaused = true }).StatusAsync(200);
        await RunAsync(due);
        (await CountIssues(id)).Must().Be(0);
        await scenario.Manager.PatchAsync(itemPath, new { isPaused = false }).StatusAsync(200);
        await RunAsync(due);
        (await CountIssues(id)).Must().Be(1);

        await scenario.Owner.DeleteAsync(itemPath).StatusAsync(200);
        await scenario.Owner.DeleteAsync(itemPath).StatusAsync(404);
        (await scenario.Owner.GetAsync(path).JsonAsync(200)).GetArrayLength().Must().Be(0);
        await RunAsync(due.AddMonths(2));
        (await CountIssues(id)).Must().Be(1);
    }

    private static object Request(DateOnly due, int interval = 1) =>
        new { taskName = "Inspect boiler", category = "HeatingAndCooling", priority = "High", intervalMonths = interval, startDate = due };

    private async Task RunAsync(DateOnly today)
    {
        await using var scope = Api.CreateScope();
        await scope.ServiceProvider.GetRequiredService<MaintenanceScheduleRunner>().RunAsync(today);
    }

    private Task<int> CountIssues(Guid scheduleId) =>
        WithDatabase(db => db.Issues.CountAsync(x => x.MaintenanceScheduleId == scheduleId));
}
