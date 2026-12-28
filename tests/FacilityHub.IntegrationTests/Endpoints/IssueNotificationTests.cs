using System.Net;
using FacilityHub.Enums;
using FacilityHub.IntegrationTests.Infrastructure;
using FacilityHub.Models.Email;

namespace FacilityHub.IntegrationTests.Endpoints;

public class IssueNotificationTests(ApiFixture api) : IntegrationTest(api)
{
    private const string FrontendUrl = "https://app.facilityhub.test";

    [Fact]
    public async Task FilingAnIssueNotifiesManagersAndOwnersButNotTheTenant()
    {
        var scenario = await CreateScenarioAsync();

        var reported = await scenario.Tenant.PostAsync("/api/issues/report", IssueRequest(scenario.FacilityId))
            .JsonAsync(201);
        var issueId = reported.Id();
        var code = reported.Text("code")!;

        AssertStatusEmail(scenario.Manager.EmailAddress, code, issueId, "Filed", "Mary");
        AssertStatusEmail(scenario.Owner.EmailAddress, code, issueId, "Filed", "Olu");
        IssueEmailsTo(scenario.Tenant.EmailAddress, code).Must().BeEmpty();
        IssueEmailsTo(scenario.Stranger.EmailAddress, code).Must().BeEmpty();
    }

    [Fact]
    public async Task LaterTransitionsNotifyTheTenantWhoFiledTheIssue()
    {
        var scenario = await CreateScenarioAsync();
        var reported = await scenario.Tenant.PostAsync("/api/issues/report", IssueRequest(scenario.FacilityId))
            .JsonAsync(201);
        var issueId = reported.Id();
        var code = reported.Text("code")!;
        var path = $"/api/issues/{issueId}";

        await scenario.Manager.PatchAsync($"{path}/validate", new { notes = "Seen" }).StatusAsync(200);
        AssertStatusEmail(scenario.Tenant.EmailAddress, code, issueId, "Validated", "Tara");
        IssueEmailsTo(scenario.Manager.EmailAddress, code).Must().HaveCount(1);
        IssueEmailsTo(scenario.Owner.EmailAddress, code).Must().HaveCount(1);

        await scenario.Owner.PatchAsync($"{path}/schedule-repair",
            new { notes = "Booked", repairerName = "Bob", repairerPhoneNumber = "0900" }).StatusAsync(200);
        AssertStatusEmail(scenario.Tenant.EmailAddress, code, issueId, "Repair scheduled", "Tara", expectedCount: 2);

        await scenario.Manager.PatchAsync($"{path}/mark-as-repaired", new { notes = "Done" }).StatusAsync(200);
        AssertStatusEmail(scenario.Tenant.EmailAddress, code, issueId, "Repaired", "Tara", expectedCount: 3);

        IssueEmailsTo(scenario.Manager.EmailAddress, code).Must().HaveCount(1);
        IssueEmailsTo(scenario.Owner.EmailAddress, code).Must().HaveCount(1);
        IssueEmailsTo(scenario.Stranger.EmailAddress, code).Must().BeEmpty();
    }

    [Fact]
    public async Task FilingByAManagerNotifiesOtherManagersAndOwnersButNotTheFiler()
    {
        var scenario = await CreateScenarioAsync();

        var reported = await scenario.Manager.PostAsync("/api/issues/report", IssueRequest(scenario.FacilityId))
            .JsonAsync(201);
        var issueId = reported.Id();
        var code = reported.Text("code")!;

        IssueEmailsTo(scenario.Manager.EmailAddress, code).Must().BeEmpty();
        AssertStatusEmail(scenario.Owner.EmailAddress, code, issueId, "Filed", "Olu");
        IssueEmailsTo(scenario.Tenant.EmailAddress, code).Must().BeEmpty();
        IssueEmailsTo(scenario.Stranger.EmailAddress, code).Must().BeEmpty();
    }

    [Fact]
    public async Task LaterTransitionsNotifyTheFilerAndTheTenantWhenAManagerFiledTheIssue()
    {
        var scenario = await CreateScenarioAsync();
        var reported = await scenario.Manager.PostAsync("/api/issues/report", IssueRequest(scenario.FacilityId))
            .JsonAsync(201);
        var issueId = reported.Id();
        var code = reported.Text("code")!;
        var path = $"/api/issues/{issueId}";

        await scenario.Owner.PatchAsync($"{path}/validate", new { notes = "Seen" }).StatusAsync(200);
        AssertStatusEmail(scenario.Manager.EmailAddress, code, issueId, "Validated", "Mary");
        AssertStatusEmail(scenario.Tenant.EmailAddress, code, issueId, "Validated", "Tara");
        IssueEmailsTo(scenario.Owner.EmailAddress, code).Must().HaveCount(1);

        await scenario.Owner.PatchAsync($"{path}/schedule-repair",
            new { notes = "Booked", repairerName = "Bob", repairerPhoneNumber = "0900" }).StatusAsync(200);
        AssertStatusEmail(scenario.Manager.EmailAddress, code, issueId, "Repair scheduled", "Mary", expectedCount: 2);
        AssertStatusEmail(scenario.Tenant.EmailAddress, code, issueId, "Repair scheduled", "Tara", expectedCount: 2);

        await scenario.Owner.PatchAsync($"{path}/mark-as-repaired", new { notes = "Done" }).StatusAsync(200);
        AssertStatusEmail(scenario.Manager.EmailAddress, code, issueId, "Repaired", "Mary", expectedCount: 3);
        AssertStatusEmail(scenario.Tenant.EmailAddress, code, issueId, "Repaired", "Tara", expectedCount: 3);

        IssueEmailsTo(scenario.Owner.EmailAddress, code).Must().HaveCount(1);
        IssueEmailsTo(scenario.Stranger.EmailAddress, code).Must().BeEmpty();
    }

    [Fact]
    public async Task StatusChangesOnAVacantFacilityNotifyTheFiler()
    {
        var manager = await RegisterAsync("Mary", "Manager");
        var owner = await RegisterAsync("Olu", "Owner");
        var facilityId = await CreateFacilityAsync(manager);
        await AddOwnerAsync(manager, facilityId, owner);

        var reported = await manager.PostAsync("/api/issues/report", IssueRequest(facilityId)).JsonAsync(201);
        var issueId = reported.Id();
        var code = reported.Text("code")!;
        var path = $"/api/issues/{issueId}";

        IssueEmailsTo(manager.EmailAddress, code).Must().BeEmpty();
        AssertStatusEmail(owner.EmailAddress, code, issueId, "Filed", "Olu");

        await owner.PatchAsync($"{path}/validate", new { }).StatusAsync(200);
        AssertStatusEmail(manager.EmailAddress, code, issueId, "Validated", "Mary");

        await owner.PatchAsync($"{path}/schedule-repair", new { }).StatusAsync(200);
        await owner.PatchAsync($"{path}/mark-as-repaired", new { }).StatusAsync(200);
        await owner.PatchAsync($"{path}/close").StatusAsync(200);

        AssertStatusEmail(manager.EmailAddress, code, issueId, "Closed", "Mary", expectedCount: 4);
        IssueEmailsTo(owner.EmailAddress, code).Must().HaveCount(1);
        (await IssueStatusAsync(issueId)).Must().Be(IssueStatus.Closed);
    }

    [Fact]
    public async Task ClosingAnIssueConfirmsToTheTenantAndNotifiesManagersAndOwners()
    {
        var scenario = await CreateScenarioAsync();
        var reported = await scenario.Tenant.PostAsync("/api/issues/report", IssueRequest(scenario.FacilityId))
            .JsonAsync(201);
        var issueId = reported.Id();
        var code = reported.Text("code")!;
        var path = $"/api/issues/{issueId}";
        await scenario.Manager.PatchAsync($"{path}/validate", new { }).StatusAsync(200);
        await scenario.Manager.PatchAsync($"{path}/schedule-repair", new { }).StatusAsync(200);
        await scenario.Manager.PatchAsync($"{path}/mark-as-repaired", new { }).StatusAsync(200);

        await scenario.Tenant.PatchAsync($"{path}/close").StatusAsync(200);

        AssertStatusEmail(scenario.Tenant.EmailAddress, code, issueId, "Closed", "Tara", expectedCount: 4);
        AssertStatusEmail(scenario.Manager.EmailAddress, code, issueId, "Closed", "Mary", expectedCount: 2);
        AssertStatusEmail(scenario.Owner.EmailAddress, code, issueId, "Closed", "Olu", expectedCount: 2);
        IssueEmailsTo(scenario.Stranger.EmailAddress, code).Must().BeEmpty();
        (await IssueStatusAsync(issueId)).Must().Be(IssueStatus.Closed);
    }

    [Fact]
    public async Task MarkingAnIssueAsDuplicateDoesNotSendAStatusEmail()
    {
        var scenario = await CreateScenarioAsync();
        var reported = await scenario.Tenant.PostAsync("/api/issues/report", IssueRequest(scenario.FacilityId))
            .JsonAsync(201);
        var code = reported.Text("code")!;

        await scenario.Manager.PatchAsync($"/api/issues/{reported.Id()}/mark-as-duplicate", new { }).StatusAsync(200);

        IssueEmailsTo(scenario.Manager.EmailAddress, code).Must().HaveCount(1);
        IssueEmailsTo(scenario.Owner.EmailAddress, code).Must().HaveCount(1);
        IssueEmailsTo(scenario.Tenant.EmailAddress, code).Must().BeEmpty();
        (await IssueStatusAsync(reported.Id())).Must().Be(IssueStatus.Duplicate);
    }

    [Fact]
    public async Task AFailedEmailDoesNotFailTheIssueTransition()
    {
        var scenario = await CreateScenarioAsync();
        Api.Emails.ThrowOnSendTo(scenario.Manager.EmailAddress);

        var reported = await scenario.Tenant.PostAsync("/api/issues/report", IssueRequest(scenario.FacilityId))
            .JsonAsync(201);
        var issueId = reported.Id();
        var code = reported.Text("code")!;

        reported.Text("status").Must().Be("Filed");
        (await IssueStatusAsync(issueId)).Must().Be(IssueStatus.Filed);
        IssueEmailsTo(scenario.Manager.EmailAddress, code).Must().BeEmpty();
        AssertStatusEmail(scenario.Owner.EmailAddress, code, issueId, "Filed", "Olu");

        Api.Emails.ThrowOnSendTo(scenario.Tenant.EmailAddress);
        await scenario.Manager.PatchAsync($"/api/issues/{issueId}/validate", new { }).StatusAsync(200);
        (await IssueStatusAsync(issueId)).Must().Be(IssueStatus.Validated);
        IssueEmailsTo(scenario.Tenant.EmailAddress, code).Must().BeEmpty();
    }

    [Fact]
    public async Task ARejectedTransitionDoesNotSendAStatusEmail()
    {
        var scenario = await CreateScenarioAsync();
        var reported = await scenario.Tenant.PostAsync("/api/issues/report", IssueRequest(scenario.FacilityId))
            .JsonAsync(201);
        var code = reported.Text("code")!;

        await scenario.Manager.PatchAsync($"/api/issues/{reported.Id()}/mark-as-repaired", new { })
            .MessageAsync(400, "Issue cannot be marked as repaired");

        IssueEmailsTo(scenario.Tenant.EmailAddress, code).Must().BeEmpty();
        IssueEmailsTo(scenario.Manager.EmailAddress, code).Must().HaveCount(1);
    }

    private List<EmailMessage> IssueEmailsTo(string emailAddress, string issueCode) =>
        Api.Emails.SentTo(emailAddress).Where(x => x.Content.Contains(issueCode)).ToList();

    private void AssertStatusEmail(string emailAddress, string issueCode, Guid issueId, string status,
        string firstName, int expectedCount = 1)
    {
        var emails = IssueEmailsTo(emailAddress, issueCode);
        emails.Must().HaveCount(expectedCount);
        var email = emails.Last();
        email.Subject.Must().Be($"Issue {issueCode} is now {status}");
        email.Content.Must().Contain($"Hey {firstName},");
        email.Content.Must().Contain("Palm Court");
        email.Content.Must().Contain(issueCode);
        email.Content.Must().Contain($"is now {status}.");
        WebUtility.HtmlDecode(email.Content).Must().Contain($"{FrontendUrl}/dashboard/issues/{issueId:D}");
    }
}
