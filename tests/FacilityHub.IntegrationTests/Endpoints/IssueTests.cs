using System.Text.Json;
using FacilityHub.Enums;
using FacilityHub.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace FacilityHub.IntegrationTests.Endpoints;

public class IssueTests(ApiFixture api) : IntegrationTest(api)
{
    [Fact]
    public async Task CostsCanBeRecordedDuringSchedulingAndCompletion()
    {
        var scenario = await CreateScenarioAsync();
        var path = $"/api/issues/{await ReportIssueAsync(scenario.Tenant, scenario.FacilityId)}";
        await scenario.Owner.PatchAsync($"{path}/validate", new { }).StatusAsync(200);
        var scheduled = await scenario.Owner.PatchAsync($"{path}/schedule-repair", new
        {
            repairCosts = new { estimatedCost = 100m, costCurrency = "NGN" }
        }).JsonAsync(200);
        scheduled.GetProperty("estimatedCost").GetDecimal().Must().Be(100m);
        var invoice = await scenario.Manager.UploadAsync($"{path}/documents", "invoice.pdf", "Other").JsonAsync(201);
        var completed = await scenario.Manager.PatchAsync($"{path}/mark-as-repaired", new
        {
            repairCosts = new { estimatedCost = 100m, actualCost = 120m, costCurrency = "NGN", invoiceDocumentId = invoice.Id() }
        }).JsonAsync(200);
        completed.GetProperty("actualCost").GetDecimal().Must().Be(120m);
        completed.GetProperty("invoiceDocumentId").GetGuid().Must().Be(invoice.Id());
        var stored = await scenario.Owner.GetAsync(path).JsonAsync(200);
        stored.GetProperty("invoiceDocumentId").GetGuid().Must().Be(invoice.Id());

        await scenario.Manager.DeleteAsync($"{path}/documents/{invoice.Id()}").StatusAsync(200);
        stored = await scenario.Owner.GetAsync(path).JsonAsync(200);
        stored.GetProperty("invoiceDocumentId").ValueKind.Must().Be(JsonValueKind.Null);
        await scenario.Manager.PatchAsync($"{path}/repair-costs", new
        {
            actualCost = 120m, costCurrency = "NGN", invoiceDocumentId = Guid.NewGuid()
        }).StatusAsync(404);
    }

    [Fact]
    public async Task RepairCostsAreValidatedAndRestrictedToOwnersAndManagers()
    {
        var scenario = await CreateScenarioAsync();
        var path = $"/api/issues/{await ReportIssueAsync(scenario.Tenant, scenario.FacilityId)}";
        var costs = new { estimatedCost = 125.50m, actualCost = 100m, costCurrency = "ngn" };

        await scenario.Tenant.PatchAsync($"{path}/repair-costs", costs).StatusAsync(403);
        await scenario.Stranger.PatchAsync($"{path}/repair-costs", costs).StatusAsync(404);
        await scenario.Owner.PatchAsync($"{path}/repair-costs",
            new { actualCost = -1m, costCurrency = "NGN" }).StatusAsync(412);
        await scenario.Manager.PatchAsync($"{path}/repair-costs", costs).StatusAsync(200);

        var issue = await scenario.Owner.GetAsync(path).JsonAsync(200);
        issue.GetProperty("estimatedCost").GetDecimal().Must().Be(125.50m);
        issue.GetProperty("actualCost").GetDecimal().Must().Be(100m);
        issue.Text("costCurrency").Must().Be("NGN");

        var issues = await scenario.Tenant.GetAsync($"/api/facilities/{scenario.FacilityId}/issues").JsonAsync(200);
        issues.EnumerateArray().Single().GetProperty("actualCost").GetDecimal().Must().Be(100m);
    }

    [Fact]
    public async Task IssueGoesFromReportToClosure()
    {
        var scenario = await CreateScenarioAsync();

        var reported = await scenario.Tenant.PostAsync("/api/issues/report", IssueRequest(scenario.FacilityId))
            .JsonAsync(201);
        var path = $"/api/issues/{reported.Id()}";
        reported.Text("status").Must().Be("Filed");
        reported.Text("priority").Must().Be("Medium");
        reported.Text("category").Must().Be("Plumbing");
        reported.GetProperty("facilityId").GetGuid().Must().Be(scenario.FacilityId);
        reported.GetProperty("filerUserId").GetGuid().Must().Be(scenario.Tenant.Id);

        var validated = await scenario.Manager.PatchAsync($"{path}/validate", new { notes = "Seen" }).JsonAsync(200);
        validated.Text("status").Must().Be("Validated");

        var scheduled = await scenario.Owner.PatchAsync($"{path}/schedule-repair",
            new { notes = "Booked", repairerName = "Bob", repairerPhoneNumber = "0900" }).JsonAsync(200);
        scheduled.Text("status").Must().Be("RepairScheduled");
        scheduled.GetProperty("scheduledRepairDate").ValueKind.Must().Be(JsonValueKind.Null);

        var repaired = await scenario.Manager.PatchAsync($"{path}/mark-as-repaired", new { notes = "Done" })
            .JsonAsync(200);
        repaired.Text("status").Must().Be("Repaired");

        await scenario.Tenant.PatchAsync($"{path}/close").StatusAsync(200);

        var closed = await scenario.Manager.GetAsync(path).JsonAsync(200);
        closed.Text("status").Must().Be("Closed");
        closed.GetProperty("repairer").Text("name").Must().Be("Bob");
        closed.GetProperty("repairer").Text("phoneNumber").Must().Be("0900");
        closed.GetProperty("scheduledRepairDate").ValueKind.Must().Be(JsonValueKind.Null);
        closed.Text("filerName").Must().Be("Tara Tenant");
        closed.GetProperty("occurredAt").GetDateTimeOffset()
            .Must().Be(new DateTimeOffset(2024, 3, 1, 8, 30, 0, TimeSpan.Zero));
    }

    [Fact]
    public async Task EveryLogEntryIsSavedWithTheActorNameAndNotes()
    {
        var scenario = await CreateScenarioAsync();
        var path = $"/api/issues/{await ReportIssueAsync(scenario.Tenant, scenario.FacilityId)}";
        await scenario.Manager.PatchAsync($"{path}/validate", new { notes = "Seen" }).StatusAsync(200);
        await scenario.Owner.PatchAsync($"{path}/schedule-repair",
            new { notes = "Booked", repairerName = "Bob", repairerPhoneNumber = "0900" }).StatusAsync(200);
        await scenario.Manager.PatchAsync($"{path}/mark-as-repaired", new { notes = "Done" }).StatusAsync(200);
        await scenario.Tenant.PatchAsync($"{path}/close").StatusAsync(200);

        var log = await scenario.Tenant.GetAsync($"{path}/logs").JsonAsync(200);
        var entries = log.EnumerateArray().ToArray();

        entries.SkipLast(1).Select(x => (x.Text("transitionedFrom"), x.Text("transitionedTo"), x.Text("notes")))
            .Must().BeSequenceEqual(
            [
                ("Repaired", "Closed", "Transitioned By: Tara Tenant\n"),
                ("RepairScheduled", "Repaired", "Transitioned By: Mary Manager\nDone"),
                ("Validated", "RepairScheduled", "Transitioned By: Olu Owner\nBooked"),
                ("Filed", "Validated", "Transitioned By: Mary Manager\nSeen")
            ]);

        var filed = entries[^1];
        filed.Text("transitionedFrom").VerifyNullable().BeNull();
        filed.Text("transitionedTo").Must().Be("Filed");
        filed.Text("notes").VerifyNullable().BeNull();
        filed.GetProperty("loggedAt").GetDateTimeOffset()
            .Must().BeWithin(TimeSpan.FromMinutes(1), DateTimeOffset.UtcNow);
    }

    [Theory]
    [InlineData("manager")]
    [InlineData("owner")]
    [InlineData("tenant")]
    public async Task OwnersManagersAndTenantsCanReportAnIssue(string role)
    {
        var scenario = await CreateScenarioAsync();

        var reported = await scenario[role].PostAsync("/api/issues/report", IssueRequest(scenario.FacilityId))
            .JsonAsync(201);

        reported.Text("status").Must().Be("Filed");
        reported.GetProperty("facilityId").GetGuid().Must().Be(scenario.FacilityId);
        reported.GetProperty("filerUserId").GetGuid().Must().Be(scenario[role].Id);
        reported.Text("filerName").Must().Be(role switch
        {
            "manager" => "Mary Manager",
            "owner" => "Olu Owner",
            _ => "Tara Tenant"
        });
        reported.GetProperty("canManage").GetBoolean().Must().Be(role is "manager" or "owner");
    }

    [Fact]
    public async Task StrangerCannotReportAnIssue()
    {
        var scenario = await CreateScenarioAsync();

        await scenario.Stranger.PostAsync("/api/issues/report", IssueRequest(scenario.FacilityId))
            .MessageAsync(403, "You cannot report issues on this facility");
    }

    [Fact]
    public async Task TenantCannotReportAnIssueOnAnotherFacility()
    {
        var scenario = await CreateScenarioAsync();
        var otherFacilityId = await CreateFacilityAsync(scenario.Manager, "Other Court");

        await scenario.Tenant.PostAsync("/api/issues/report", IssueRequest(otherFacilityId))
            .MessageAsync(403, "You cannot report issues on this facility");
    }

    [Theory]
    [InlineData("manager")]
    [InlineData("owner")]
    public async Task OwnersAndManagersCanReportAnIssueOnAVacantFacility(string role)
    {
        var manager = await RegisterAsync("Mary", "Manager");
        var owner = await RegisterAsync("Olu", "Owner");
        var facilityId = await CreateFacilityAsync(manager);
        await AddOwnerAsync(manager, facilityId, owner);
        var filer = role == "owner" ? owner : manager;

        var reported = await filer.PostAsync("/api/issues/report", IssueRequest(facilityId)).JsonAsync(201);
        var issueId = reported.Id();

        reported.GetProperty("filerUserId").GetGuid().Must().Be(filer.Id);
        reported.GetProperty("filerTenantId").ValueKind.Must().Be(System.Text.Json.JsonValueKind.Null);
        await filer.GetAsync($"/api/issues/{issueId}").StatusAsync(200);
        (await filer.GetAsync("/api/issues").JsonAsync(200)).ItemIds().Must().Contain(issueId);
    }

    [Fact]
    public async Task ReportIsValidated()
    {
        var tenant = await RegisterAsync();

        var invalidFields = await tenant.PostAsync("/api/issues/report", new
        {
            facilityId = Guid.Empty,
            occurredAt = DateTimeOffset.UtcNow.AddDays(1),
            description = "",
            location = ""
        }).InvalidFieldsAsync();

        invalidFields.Must().BeSequenceEqual(["Category", "Description", "FacilityId", "Location", "OccurredAt"]);
    }

    [Fact]
    public async Task ReportStoresTheChosenPriorityAndCategory()
    {
        var scenario = await CreateScenarioAsync();

        var reported = await scenario.Tenant.PostAsync("/api/issues/report", new
        {
            facilityId = scenario.FacilityId,
            occurredAt = new DateTimeOffset(2024, 3, 1, 9, 30, 0, TimeSpan.FromHours(1)),
            description = "The boiler is cold",
            location = "Utility room",
            priority = "Low",
            category = "HeatingAndCooling"
        }).JsonAsync(201);

        reported.Text("priority").Must().Be("Low");
        reported.Text("category").Must().Be("HeatingAndCooling");

        var stored = await scenario.Manager.GetAsync($"/api/issues/{reported.Id()}").JsonAsync(200);
        stored.Text("priority").Must().Be("Low");
        stored.Text("category").Must().Be("HeatingAndCooling");
    }

    [Fact]
    public async Task ReportRejectsUnknownPriorityAndCategoryValues()
    {
        var scenario = await CreateScenarioAsync();

        (await scenario.Tenant.PostAsync("/api/issues/report", new
        {
            facilityId = scenario.FacilityId,
            occurredAt = new DateTimeOffset(2024, 3, 1, 9, 30, 0, TimeSpan.FromHours(1)),
            description = "The tap leaks",
            location = "Kitchen",
            priority = 999,
            category = 999
        }).InvalidFieldsAsync()).Must().BeSequenceEqual(["Category", "Priority"]);
    }

    [Theory]
    [InlineData("manager")]
    [InlineData("owner")]
    public async Task ManagersAndOwnersCanChangeThePriority(string role)
    {
        var scenario = await CreateScenarioAsync();
        var issueId = await ReportIssueAsync(scenario.Tenant, scenario.FacilityId);
        var path = $"/api/issues/{issueId}";

        await scenario.Manager.PatchAsync($"{path}/validate", new { notes = "Seen" }).StatusAsync(200);

        var updated = await scenario[role].PatchAsync($"{path}/priority", new { priority = "Emergency" })
            .JsonAsync(200);
        updated.Text("priority").Must().Be("Emergency");
        updated.Text("category").Must().Be("Plumbing");
        updated.Text("status").Must().Be("Validated");
        updated.GetProperty("canManage").GetBoolean().Must().BeTrue();

        (await scenario.Tenant.GetAsync(path).JsonAsync(200)).Text("priority").Must().Be("Emergency");
    }

    [Fact]
    public async Task TenantCannotChangeThePriority()
    {
        var scenario = await CreateScenarioAsync();
        var issueId = await ReportIssueAsync(scenario.Tenant, scenario.FacilityId);

        await scenario.Tenant.PatchAsync($"/api/issues/{issueId}/priority", new { priority = "High" })
            .MessageAsync(403, "You cannot manage this issue");

        (await scenario.Manager.GetAsync($"/api/issues/{issueId}").JsonAsync(200)).Text("priority")
            .Must().Be("Medium");
    }

    [Fact]
    public async Task PriorityChangeIsValidated()
    {
        var scenario = await CreateScenarioAsync();
        var issueId = await ReportIssueAsync(scenario.Tenant, scenario.FacilityId);

        (await scenario.Manager.PatchAsync($"/api/issues/{issueId}/priority", new { })
            .InvalidFieldsAsync()).Must().BeSequenceEqual(["Priority"]);
        (await scenario.Manager.PatchAsync($"/api/issues/{issueId}/priority", new { priority = 999 })
            .InvalidFieldsAsync()).Must().BeSequenceEqual(["Priority"]);
    }

    [Theory]
    [InlineData("manager")]
    [InlineData("owner")]
    [InlineData("tenant")]
    public async Task EveryoneConnectedToAnIssueCanSeeIt(string role)
    {
        var scenario = await CreateScenarioAsync();
        var issueId = await ReportIssueAsync(scenario.Tenant, scenario.FacilityId);

        await scenario[role].GetAsync($"/api/issues/{issueId}").StatusAsync(200);
        await scenario[role].GetAsync($"/api/issues/{issueId}/logs").StatusAsync(200);
        await scenario[role].GetAsync($"/api/issues/{issueId}/comments").StatusAsync(200);
        (await scenario[role].GetAsync("/api/issues").JsonAsync(200)).ItemIds().Must().BeSequenceEqual([issueId]);
    }

    [Fact]
    public async Task StrangerCannotSeeOrChangeAnIssue()
    {
        var scenario = await CreateScenarioAsync();
        var issueId = await ReportIssueAsync(scenario.Tenant, scenario.FacilityId);
        var path = $"/api/issues/{issueId}";
        await scenario.Tenant.UploadAsync($"{path}/documents", "leak.jpg").StatusAsync(201);

        (await scenario.Stranger.GetAsync("/api/issues").JsonAsync(200)).ItemIds().Must().BeEmpty();
        (await scenario.Stranger.GetAsync($"{path}/documents").JsonAsync(200)).Ids().Must().BeEmpty();
        await scenario.Stranger.GetAsync(path).MessageAsync(404, "Issue not found");
        await scenario.Stranger.GetAsync($"{path}/logs").StatusAsync(404);
        await scenario.Stranger.GetAsync($"{path}/comments").MessageAsync(404, "Issue not found");
        await scenario.Stranger.PostAsync($"{path}/comments", new { body = "Can I help?" })
            .MessageAsync(404, "Issue not found");
        await scenario.Stranger.UploadAsync($"{path}/documents", "leak.jpg").StatusAsync(404);
        foreach (var action in new[]
                     { "validate", "schedule-repair", "mark-as-duplicate", "mark-as-repaired", "close" })
            await scenario.Stranger.PatchAsync($"{path}/{action}", new { }).StatusAsync(404);
        await scenario.Stranger.PatchAsync($"{path}/reopen", new { reason = "Still broken" }).StatusAsync(404);
        await scenario.Stranger.PatchAsync($"{path}/priority", new { priority = "High" }).StatusAsync(404);

        (await IssueStatusAsync(issueId)).Must().Be(IssueStatus.Filed);
    }

    [Fact]
    public async Task TransitionsOutOfOrderAreRejected()
    {
        var scenario = await CreateScenarioAsync();
        var issueId = await ReportIssueAsync(scenario.Tenant, scenario.FacilityId);
        var path = $"/api/issues/{issueId}";

        await scenario.Manager.PatchAsync($"{path}/mark-as-repaired", new { })
            .MessageAsync(400, "Issue cannot be marked as repaired");
        await scenario.Tenant.PatchAsync($"{path}/close").MessageAsync(400, "Issue cannot be closed/resolved");
        await scenario.Tenant.PatchAsync($"{path}/reopen", new { reason = "Still broken" })
            .MessageAsync(400, "Issue cannot be reopened");
        await scenario.Manager.PatchAsync($"{path}/schedule-repair", new { })
            .MessageAsync(400, "Issue cannot be scheduled for repair");
        (await IssueStatusAsync(issueId)).Must().Be(IssueStatus.Filed);

        await scenario.Manager.PatchAsync($"{path}/mark-as-duplicate", new { }).StatusAsync(200);
        await scenario.Manager.PatchAsync($"{path}/mark-as-duplicate", new { })
            .MessageAsync(400, "Issue cannot be marked as a duplicate");
        await scenario.Manager.PatchAsync($"{path}/validate", new { })
            .MessageAsync(400, "Issue cannot be validated");
        await scenario.Manager.PatchAsync($"{path}/schedule-repair", new { })
            .MessageAsync(400, "Issue cannot be scheduled for repair");
        (await IssueStatusAsync(issueId)).Must().Be(IssueStatus.Duplicate);
    }

    [Fact]
    public async Task ManagerCannotCloseARepairedIssue()
    {
        var scenario = await CreateScenarioAsync();
        var path = $"/api/issues/{await ReportIssueAsync(scenario.Tenant, scenario.FacilityId)}";
        await scenario.Manager.PatchAsync($"{path}/validate", new { }).StatusAsync(200);
        await scenario.Manager.PatchAsync($"{path}/schedule-repair", new { }).StatusAsync(200);
        await scenario.Manager.PatchAsync($"{path}/mark-as-repaired", new { }).StatusAsync(200);

        await scenario.Manager.PatchAsync($"{path}/close").StatusAsync(400);
        await scenario.Tenant.PatchAsync($"{path}/close").StatusAsync(200);
    }

    [Theory]
    [InlineData("manager")]
    [InlineData("owner")]
    public async Task OnlyTheFilingTenantCanReopenARepairedIssue(string role)
    {
        var scenario = await CreateScenarioAsync();
        var path = $"/api/issues/{await ReportIssueAsync(scenario.Tenant, scenario.FacilityId)}";
        await scenario.Manager.PatchAsync($"{path}/validate", new { }).StatusAsync(200);
        await scenario.Manager.PatchAsync($"{path}/schedule-repair", new { }).StatusAsync(200);
        await scenario.Manager.PatchAsync($"{path}/mark-as-repaired", new { }).StatusAsync(200);

        await scenario[role].PatchAsync($"{path}/reopen", new { reason = "Still broken" })
            .MessageAsync(400, "Issue cannot be reopened");
        (await scenario.Tenant.GetAsync(path).JsonAsync(200)).Text("status").Must().Be("Repaired");

        var reopened = await scenario.Tenant.PatchAsync($"{path}/reopen", new { reason = "The tap still leaks" })
            .JsonAsync(200);
        reopened.Text("status").Must().Be("Filed");

        var log = await scenario.Manager.GetAsync($"{path}/logs").JsonAsync(200);
        var latest = log.EnumerateArray().First();
        latest.Text("transitionedFrom").Must().Be("Repaired");
        latest.Text("transitionedTo").Must().Be("Filed");
        latest.Text("notes").Must().Be("Transitioned By: Tara Tenant\nThe tap still leaks");
    }

    [Fact]
    public async Task ReopenRequiresAReason()
    {
        var scenario = await CreateScenarioAsync();
        var path = $"/api/issues/{await ReportIssueAsync(scenario.Tenant, scenario.FacilityId)}";
        await scenario.Manager.PatchAsync($"{path}/validate", new { }).StatusAsync(200);
        await scenario.Manager.PatchAsync($"{path}/schedule-repair", new { }).StatusAsync(200);
        await scenario.Manager.PatchAsync($"{path}/mark-as-repaired", new { }).StatusAsync(200);

        (await scenario.Tenant.PatchAsync($"{path}/reopen", new { reason = "" }).InvalidFieldsAsync())
            .Must().BeSequenceEqual(["Reason"]);
        (await scenario.Tenant.PatchAsync($"{path}/reopen", new { }).InvalidFieldsAsync())
            .Must().BeSequenceEqual(["Reason"]);
        (await scenario.Tenant.GetAsync(path).JsonAsync(200)).Text("status").Must().Be("Repaired");
    }

    [Fact]
    public async Task AReopenedIssueCanBeValidatedAndScheduledAgain()
    {
        var scenario = await CreateScenarioAsync();
        var issueId = await ReportIssueAsync(scenario.Tenant, scenario.FacilityId);
        var path = $"/api/issues/{issueId}";
        await scenario.Manager.PatchAsync($"{path}/validate", new { }).StatusAsync(200);
        await scenario.Manager.PatchAsync($"{path}/schedule-repair", new { }).StatusAsync(200);
        await scenario.Manager.PatchAsync($"{path}/mark-as-repaired", new { }).StatusAsync(200);
        await scenario.Tenant.PatchAsync($"{path}/reopen", new { reason = "The tap still leaks" }).StatusAsync(200);

        await scenario.Tenant.PatchAsync($"{path}/reopen", new { reason = "Still broken" })
            .MessageAsync(400, "Issue cannot be reopened");
        await scenario.Manager.PatchAsync($"{path}/schedule-repair", new { })
            .MessageAsync(400, "Issue cannot be scheduled for repair");

        var validated = await scenario.Manager.PatchAsync($"{path}/validate", new { notes = "Seen again" })
            .JsonAsync(200);
        validated.Text("status").Must().Be("Validated");

        var scheduled = await scenario.Owner.PatchAsync($"{path}/schedule-repair",
            new { notes = "Booked", repairerName = "Bob", repairerPhoneNumber = "0900" }).JsonAsync(200);
        scheduled.Text("status").Must().Be("RepairScheduled");

        await scenario.Manager.PatchAsync($"{path}/mark-as-repaired", new { notes = "Washer replaced" })
            .StatusAsync(200);
        await scenario.Tenant.PatchAsync($"{path}/close").StatusAsync(200);
        (await IssueStatusAsync(issueId)).Must().Be(IssueStatus.Closed);
    }

    [Fact]
    public async Task ReopenIsRejectedUnlessTheIssueIsRepaired()
    {
        var scenario = await CreateScenarioAsync();
        var issueId = await ReportIssueAsync(scenario.Tenant, scenario.FacilityId);
        var path = $"/api/issues/{issueId}";

        await scenario.Tenant.PatchAsync($"{path}/reopen", new { reason = "Still broken" })
            .MessageAsync(400, "Issue cannot be reopened");
        (await IssueStatusAsync(issueId)).Must().Be(IssueStatus.Filed);

        await scenario.Manager.PatchAsync($"{path}/validate", new { }).StatusAsync(200);
        await scenario.Tenant.PatchAsync($"{path}/reopen", new { reason = "Still broken" })
            .MessageAsync(400, "Issue cannot be reopened");
        (await IssueStatusAsync(issueId)).Must().Be(IssueStatus.Validated);

        await scenario.Manager.PatchAsync($"{path}/schedule-repair", new { }).StatusAsync(200);
        await scenario.Tenant.PatchAsync($"{path}/reopen", new { reason = "Still broken" })
            .MessageAsync(400, "Issue cannot be reopened");
        (await IssueStatusAsync(issueId)).Must().Be(IssueStatus.RepairScheduled);

        await scenario.Manager.PatchAsync($"{path}/mark-as-repaired", new { }).StatusAsync(200);
        await scenario.Tenant.PatchAsync($"{path}/close").StatusAsync(200);
        await scenario.Tenant.PatchAsync($"{path}/reopen", new { reason = "Still broken" })
            .MessageAsync(400, "Issue cannot be reopened");
        (await IssueStatusAsync(issueId)).Must().Be(IssueStatus.Closed);

        var duplicateId = await ReportIssueAsync(scenario.Tenant, scenario.FacilityId);
        await scenario.Manager.PatchAsync($"/api/issues/{duplicateId}/mark-as-duplicate", new { }).StatusAsync(200);
        await scenario.Tenant.PatchAsync($"/api/issues/{duplicateId}/reopen", new { reason = "Still broken" })
            .MessageAsync(400, "Issue cannot be reopened");
        (await IssueStatusAsync(duplicateId)).Must().Be(IssueStatus.Duplicate);
    }

    [Fact]
    public async Task TenantCanCloseAnIssueAManagerFiledOnTheirBehalf()
    {
        var scenario = await CreateScenarioAsync();
        var reported = await scenario.Manager.PostAsync("/api/issues/report", IssueRequest(scenario.FacilityId))
            .JsonAsync(201);
        var issueId = reported.Id();
        var path = $"/api/issues/{issueId}";

        reported.Text("filerName").Must().Be("Mary Manager");
        await scenario.Tenant.GetAsync(path).StatusAsync(200);
        (await scenario.Tenant.GetAsync("/api/issues").JsonAsync(200)).ItemIds().Must().Contain(issueId);

        await scenario.Manager.PatchAsync($"{path}/validate", new { }).StatusAsync(200);
        await scenario.Manager.PatchAsync($"{path}/schedule-repair", new { }).StatusAsync(200);
        var repaired = await scenario.Manager.PatchAsync($"{path}/mark-as-repaired", new { }).JsonAsync(200);
        repaired.GetProperty("canClose").GetBoolean().Must().BeFalse();

        var tenantView = await scenario.Tenant.GetAsync(path).JsonAsync(200);
        tenantView.GetProperty("canClose").GetBoolean().Must().BeTrue();
        tenantView.GetProperty("canManage").GetBoolean().Must().BeFalse();

        await scenario.Manager.PatchAsync($"{path}/close").StatusAsync(400);
        await scenario.Tenant.PatchAsync($"{path}/close").StatusAsync(200);
        (await IssueStatusAsync(issueId)).Must().Be(IssueStatus.Closed);
    }

    [Fact]
    public async Task OwnerOrManagerCanCloseARepairedIssueOnAVacantFacility()
    {
        var manager = await RegisterAsync("Mary", "Manager");
        var owner = await RegisterAsync("Olu", "Owner");
        var facilityId = await CreateFacilityAsync(manager);
        await AddOwnerAsync(manager, facilityId, owner);
        var issueId = await ReportIssueAsync(manager, facilityId);
        var path = $"/api/issues/{issueId}";

        await manager.PatchAsync($"{path}/validate", new { }).StatusAsync(200);
        await manager.PatchAsync($"{path}/schedule-repair", new { }).StatusAsync(200);
        var repaired = await manager.PatchAsync($"{path}/mark-as-repaired", new { }).JsonAsync(200);
        repaired.GetProperty("canClose").GetBoolean().Must().BeTrue();

        await owner.PatchAsync($"{path}/close").StatusAsync(200);
        (await IssueStatusAsync(issueId)).Must().Be(IssueStatus.Closed);
    }

    [Fact]
    public async Task RepairCanBeScheduledOnlyAfterTheIssueIsValidated()
    {
        var scenario = await CreateScenarioAsync();
        var issueId = await ReportIssueAsync(scenario.Tenant, scenario.FacilityId);
        var path = $"/api/issues/{issueId}";

        await scenario.Manager.PatchAsync($"{path}/schedule-repair", new { })
            .MessageAsync(400, "Issue cannot be scheduled for repair");
        (await IssueStatusAsync(issueId)).Must().Be(IssueStatus.Filed);

        await scenario.Manager.PatchAsync($"{path}/validate", new { }).StatusAsync(200);
        await scenario.Manager.PatchAsync($"{path}/schedule-repair",
            new { notes = "Booked", repairerName = "Bob", repairerPhoneNumber = "0900" }).StatusAsync(200);
        (await IssueStatusAsync(issueId)).Must().Be(IssueStatus.RepairScheduled);

        await scenario.Manager.PatchAsync($"{path}/schedule-repair", new { })
            .MessageAsync(400, "Issue cannot be scheduled for repair");
        (await IssueStatusAsync(issueId)).Must().Be(IssueStatus.RepairScheduled);
    }

    [Fact]
    public async Task ScheduleRepairStoresAndReturnsTheWindow()
    {
        var scenario = await CreateScenarioAsync();
        var issueId = await ReportIssueAsync(scenario.Tenant, scenario.FacilityId);
        var path = $"/api/issues/{issueId}";
        var date = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(2));
        await scenario.Manager.PatchAsync($"{path}/validate", new { }).StatusAsync(200);

        var scheduled = await scenario.Manager.PatchAsync($"{path}/schedule-repair", new
        {
            notes = "Booked",
            repairerName = "Bob",
            repairerPhoneNumber = "0900",
            scheduledRepairDate = date,
            scheduledRepairStartTime = new TimeOnly(9, 0),
            scheduledRepairEndTime = new TimeOnly(12, 0)
        }).JsonAsync(200);

        scheduled.Text("status").Must().Be("RepairScheduled");
        scheduled.Text("scheduledRepairDate").Must().Be(date.ToString("yyyy-MM-dd"));
        scheduled.Text("scheduledRepairStartTime").Must().Be("09:00:00");
        scheduled.Text("scheduledRepairEndTime").Must().Be("12:00:00");

        var loaded = await scenario.Tenant.GetAsync(path).JsonAsync(200);
        loaded.Text("scheduledRepairDate").Must().Be(date.ToString("yyyy-MM-dd"));
        loaded.Text("scheduledRepairStartTime").Must().Be("09:00:00");
        loaded.Text("scheduledRepairEndTime").Must().Be("12:00:00");

        var stored = await WithDatabase(db => db.Issues.AsNoTracking().SingleAsync(x => x.Id == issueId));
        stored.ScheduledRepairDate.Must().Be(date);
        stored.ScheduledRepairStartTime.Must().Be(new TimeOnly(9, 0));
        stored.ScheduledRepairEndTime.Must().Be(new TimeOnly(12, 0));
    }

    [Fact]
    public async Task ScheduleRepairAcceptsADateWithoutTimes()
    {
        var scenario = await CreateScenarioAsync();
        var issueId = await ReportIssueAsync(scenario.Tenant, scenario.FacilityId);
        var path = $"/api/issues/{issueId}";
        var date = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(3));
        await scenario.Manager.PatchAsync($"{path}/validate", new { }).StatusAsync(200);

        var scheduled = await scenario.Manager.PatchAsync($"{path}/schedule-repair", new
        {
            scheduledRepairDate = date
        }).JsonAsync(200);

        scheduled.Text("scheduledRepairDate").Must().Be(date.ToString("yyyy-MM-dd"));
        scheduled.GetProperty("scheduledRepairStartTime").ValueKind.Must().Be(JsonValueKind.Null);
        scheduled.GetProperty("scheduledRepairEndTime").ValueKind.Must().Be(JsonValueKind.Null);
    }

    [Fact]
    public async Task ScheduleRepairRejectsAnInvalidWindowWith412()
    {
        var scenario = await CreateScenarioAsync();
        var issueId = await ReportIssueAsync(scenario.Tenant, scenario.FacilityId);
        var path = $"/api/issues/{issueId}";
        await scenario.Manager.PatchAsync($"{path}/validate", new { }).StatusAsync(200);

        (await scenario.Manager.PatchAsync($"{path}/schedule-repair", new
        {
            scheduledRepairDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-1))
        }).InvalidFieldsAsync()).Must().BeSequenceEqual(["ScheduledRepairDate"]);

        (await scenario.Manager.PatchAsync($"{path}/schedule-repair", new
        {
            scheduledRepairDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(2)),
            scheduledRepairStartTime = new TimeOnly(12, 0),
            scheduledRepairEndTime = new TimeOnly(9, 0)
        }).InvalidFieldsAsync()).Must().BeSequenceEqual(["ScheduledRepairEndTime"]);

        (await scenario.Manager.PatchAsync($"{path}/schedule-repair", new
        {
            scheduledRepairStartTime = new TimeOnly(9, 0)
        }).InvalidFieldsAsync()).Must().BeSequenceEqual(["ScheduledRepairDate"]);

        (await IssueStatusAsync(issueId)).Must().Be(IssueStatus.Validated);
    }

    [Fact]
    public async Task TenantCannotTakeAnIssueThroughManagerSteps()
    {
        var scenario = await CreateScenarioAsync();
        var issueId = await ReportIssueAsync(scenario.Tenant, scenario.FacilityId);
        var path = $"/api/issues/{issueId}";

        foreach (var action in new[] { "validate", "schedule-repair", "mark-as-repaired" })
            await scenario.Tenant.PatchAsync($"{path}/{action}", new { })
                .MessageAsync(403, "You cannot manage this issue");

        (await IssueStatusAsync(issueId)).Must().Be(IssueStatus.Filed);

        await scenario.Manager.PatchAsync($"{path}/validate", new { }).StatusAsync(200);
        await scenario.Manager.PatchAsync($"{path}/schedule-repair", new { }).StatusAsync(200);
        await scenario.Manager.PatchAsync($"{path}/mark-as-repaired", new { }).StatusAsync(200);
        await scenario.Tenant.PatchAsync($"{path}/close").StatusAsync(200);
        (await IssueStatusAsync(issueId)).Must().Be(IssueStatus.Closed);
    }

    [Fact]
    public async Task TenantCannotMarkAnIssueAsDuplicate()
    {
        var scenario = await CreateScenarioAsync();
        var issueId = await ReportIssueAsync(scenario.Tenant, scenario.FacilityId);

        await scenario.Tenant.PatchAsync($"/api/issues/{issueId}/mark-as-duplicate", new { })
            .MessageAsync(403, "You cannot manage this issue");

        (await IssueStatusAsync(issueId)).Must().Be(IssueStatus.Filed);
    }

    [Fact]
    public async Task EvidenceCanBeUploadedByTheTenantAndDeletedByTheManager()
    {
        var scenario = await CreateScenarioAsync();
        var path = $"/api/issues/{await ReportIssueAsync(scenario.Tenant, scenario.FacilityId)}/documents";

        var uploaded = await scenario.Tenant.UploadAsync(path, "leak.jpg", "IssueEvidence").JsonAsync(201);

        uploaded.Text("type").Must().Be("IssueEvidence");
        uploaded.Text("createdBy").Must().Be("Tara Tenant");
        (await scenario.Manager.GetAsync(path).JsonAsync(200)).Ids().Must().BeSequenceEqual([uploaded.Id()]);

        await scenario.Stranger.DeleteAsync($"{path}/{uploaded.Id()}").MessageAsync(404, "Document not found");
        await scenario.Manager.DeleteAsync($"{path}/{uploaded.Id()}").StatusAsync(200);

        (await scenario.Tenant.GetAsync(path).JsonAsync(200)).Ids().Must().BeEmpty();
    }

    [Fact]
    public async Task EvidenceUploadRejectsUnsupportedFilesAndReportsStorageFailures()
    {
        var scenario = await CreateScenarioAsync();
        var path = $"/api/issues/{await ReportIssueAsync(scenario.Tenant, scenario.FacilityId)}/documents";

        (await scenario.Tenant.UploadAsync(path, "lease.docx").InvalidFieldsAsync()).Must().BeSequenceEqual(["File"]);
        await scenario.Tenant.UploadAsync(path, FakeMediaHandlerService.FileNameThatFailsToUpload)
            .MessageAsync(400, "Document upload failed.");
    }

    [Fact]
    public async Task ParticipantsCanCommentWithoutChangingTheIssueStatus()
    {
        var scenario = await CreateScenarioAsync();
        var issueId = await ReportIssueAsync(scenario.Tenant, scenario.FacilityId);
        var path = $"/api/issues/{issueId}";

        var tenantComment = await scenario.Tenant.PostAsync($"{path}/comments",
            new { body = "The leak started this morning." }).JsonAsync(201);
        tenantComment.Text("body").Must().Be("The leak started this morning.");
        tenantComment.Text("authorName").Must().Be("Tara Tenant");
        tenantComment.GetProperty("createdAt").GetDateTimeOffset()
            .Must().BeWithin(TimeSpan.FromMinutes(1), DateTimeOffset.UtcNow);

        await scenario.Manager.PostAsync($"{path}/comments", new { body = "We will send a plumber." })
            .StatusAsync(201);
        await scenario.Owner.PostAsync($"{path}/comments", new { body = "Please share access times." })
            .StatusAsync(201);

        var comments = (await scenario.Tenant.GetAsync($"{path}/comments").JsonAsync(200))
            .EnumerateArray().ToArray();
        comments.Select(x => (x.Text("authorName"), x.Text("body"))).Must().BeSequenceEqual(
        [
            ("Tara Tenant", "The leak started this morning."),
            ("Mary Manager", "We will send a plumber."),
            ("Olu Owner", "Please share access times.")
        ]);
        comments.Select(x => x.GetProperty("createdAt").GetDateTimeOffset())
            .Must().BeSequenceEqual(comments.Select(x => x.GetProperty("createdAt").GetDateTimeOffset())
                .OrderBy(x => x));

        (await scenario.Manager.GetAsync($"{path}/comments").JsonAsync(200)).Ids()
            .Must().BeSequenceEqual(comments.Select(x => x.Id()));
        (await IssueStatusAsync(issueId)).Must().Be(IssueStatus.Filed);
        (await scenario.Tenant.GetAsync($"{path}/logs").JsonAsync(200)).EnumerateArray().Must().HaveCount(1);
    }

    [Fact]
    public async Task CommentIsValidated()
    {
        var scenario = await CreateScenarioAsync();
        var path = $"/api/issues/{await ReportIssueAsync(scenario.Tenant, scenario.FacilityId)}/comments";

        (await scenario.Tenant.PostAsync(path, new { body = "" }).InvalidFieldsAsync())
            .Must().BeSequenceEqual(["Body"]);
        (await scenario.Manager.PostAsync(path, new { body = new string('c', 4097) }).InvalidFieldsAsync())
            .Must().BeSequenceEqual(["Body"]);
        (await scenario.Tenant.GetAsync(path).JsonAsync(200)).Ids().Must().BeEmpty();
    }

    [Fact]
    public async Task PreviousTenantCanCommentOnIssuesTheyFiledButTheNewTenantCannot()
    {
        var scenario = await CreateScenarioAsync();
        var issueId = await ReportIssueAsync(scenario.Tenant, scenario.FacilityId);
        var path = $"/api/issues/{issueId}/comments";
        var newTenant = await RegisterAsync("Nina", "Newtenant");
        await SetTenantAsync(scenario.Manager, scenario.FacilityId, newTenant.EmailAddress);

        await scenario.Tenant.PostAsync(path, new { body = "I still need an update." }).StatusAsync(201);
        (await scenario.Tenant.GetAsync(path).JsonAsync(200)).EnumerateArray().Must().HaveCount(1);

        await newTenant.GetAsync(path).MessageAsync(404, "Issue not found");
        await newTenant.PostAsync(path, new { body = "Is this mine now?" })
            .MessageAsync(404, "Issue not found");
    }

    [Fact]
    public async Task ChangingAnIssueIsForbiddenWhenTheAccountNoLongerExists()
    {
        var user = await RegisterDeletedUserAsync();
        var path = $"/api/issues/{Guid.NewGuid()}";

        await user.GetAsync($"{path}/logs").StatusAsync(403);
        await user.PostAsync($"{path}/comments", new { body = "Still here?" }).StatusAsync(403);
        await user.UploadAsync($"{path}/documents", "leak.jpg").StatusAsync(403);
        foreach (var action in new[]
                     { "validate", "schedule-repair", "mark-as-duplicate", "mark-as-repaired", "close" })
            await user.PatchAsync($"{path}/{action}", new { }).StatusAsync(403);
        await user.PatchAsync($"{path}/reopen", new { reason = "Still broken" }).StatusAsync(403);
        await user.PatchAsync($"{path}/priority", new { priority = "High" }).StatusAsync(403);
    }
}
