using FacilityHub.Enums;
using FacilityHub.IntegrationTests.Infrastructure;
using FacilityHub.Models.Data;
using Microsoft.EntityFrameworkCore;

namespace FacilityHub.IntegrationTests.Endpoints;

public class InvitationTests(ApiFixture api) : IntegrationTest(api)
{
    [Theory]
    [InlineData("manager", "Facility Manager", FacilityInvitationType.FacilityManager)]
    [InlineData("owner", "Facility Owner", FacilityInvitationType.FacilityOwner)]
    public async Task InvitedContributorCanValidateAndClaimTheInvitation(string type, string emailedRole,
        FacilityInvitationType storedType)
    {
        var manager = await RegisterAsync("Mary", "Manager");
        var invitee = await RegisterAsync();
        var facilityId = await CreateFacilityAsync(manager);

        await InviteAsync(manager, type, facilityId, invitee.EmailAddress).StatusAsync(204);

        var emails = Api.Emails.SentTo(invitee.EmailAddress);
        emails.Must().HaveCount(1);
        var email = emails.Single();
        email.Content.Must().Contain($"a {emailedRole} by Mary Manager.");
        var invitation = await FindInvitationAsync(facilityId, invitee.EmailAddress);
        AssertInvitationEmailContainsClaimDetails(email.Content, invitation);
        invitation.Type.Must().Be(storedType);
        await ValidateAsync(invitation).MessageAsync(200, "Invitation valid");
        await invitee.GetAsync($"/api/facilities/{facilityId}").StatusAsync(404);

        await ClaimAsync(invitee, invitation).StatusAsync(204);

        await invitee.GetAsync($"/api/facilities/{facilityId}").StatusAsync(200);
        await ValidateAsync(invitation).MessageAsync(400, "Invalid invitation");
        await ClaimAsync(invitee, invitation).MessageAsync(400, "Invalid invitation");
    }

    [Fact]
    public async Task InvitationEmailContainsWhatIsNeededToClaimIt()
    {
        var manager = await RegisterAsync();
        var emailAddress = NewEmailAddress();
        var facilityId = await CreateFacilityAsync(manager);

        await InviteAsync(manager, "manager", facilityId, emailAddress).StatusAsync(204);

        var emails = Api.Emails.SentTo(emailAddress);
        emails.Must().HaveCount(1);
        var email = emails.Single();
        var invitation = await FindInvitationAsync(facilityId, emailAddress);
        AssertInvitationEmailContainsClaimDetails(email.Content, invitation);
    }

    [Fact]
    public async Task InvitingAgainReplacesTheTokenOfAnUnclaimedInvitation()
    {
        var manager = await RegisterAsync();
        var invitee = await RegisterAsync();
        var facilityId = await CreateFacilityAsync(manager);
        await InviteAsync(manager, "manager", facilityId, invitee.EmailAddress).StatusAsync(204);
        var first = await FindInvitationAsync(facilityId, invitee.EmailAddress);

        await InviteAsync(manager, "manager", facilityId, invitee.EmailAddress.ToUpperInvariant()).StatusAsync(204);

        var second = await FindInvitationAsync(facilityId, invitee.EmailAddress);
        second.Id.Must().Be(first.Id);
        await ClaimAsync(invitee, first).StatusAsync(400);
        await ClaimAsync(invitee, second).StatusAsync(204);
    }

    [Fact]
    public async Task InvitingSomeoneWhoAlreadyClaimedIsAConflict()
    {
        var scenario = await CreateScenarioAsync();
        var invitation = await FindInvitationAsync(scenario.FacilityId, scenario.Owner.EmailAddress);
        var claimToken = invitation.ClaimToken;
        var expiresAt = invitation.ExpiresAt;

        await InviteAsync(scenario.Manager, "owner", scenario.FacilityId, scenario.Owner.EmailAddress)
            .MessageAsync(409, "This invitation has already been claimed");

        var unchanged = await FindInvitationAsync(scenario.FacilityId, scenario.Owner.EmailAddress);
        unchanged.IsClaimed.Must().BeTrue();
        unchanged.ClaimToken.Must().Be(claimToken);
        unchanged.ExpiresAt.Must().Be(expiresAt);
        Api.Emails.SentTo(scenario.Owner.EmailAddress).Must().HaveCount(1);
    }

    [Fact]
    public async Task ExpiredInvitationCannotBeValidatedOrClaimed()
    {
        var manager = await RegisterAsync();
        var invitee = await RegisterAsync();
        var facilityId = await CreateFacilityAsync(manager);
        await InviteAsync(manager, "manager", facilityId, invitee.EmailAddress).StatusAsync(204);
        var invitation = await FindInvitationAsync(facilityId, invitee.EmailAddress);
        var expiredAt = DateTimeOffset.UtcNow.AddMinutes(-1);
        await WithDatabase(db => db.FacilityInvitations.Where(x => x.Id == invitation.Id)
            .ExecuteUpdateAsync(x => x.SetProperty(y => y.ExpiresAt, expiredAt)));

        await ValidateAsync(invitation).MessageAsync(400, "Invalid invitation");
        await ClaimAsync(invitee, invitation).MessageAsync(400, "Invalid invitation");
    }

    [Fact]
    public async Task InvitationNeedsTheRightIdAndToken()
    {
        var manager = await RegisterAsync();
        var invitee = await RegisterAsync();
        var facilityId = await CreateFacilityAsync(manager);
        await InviteAsync(manager, "manager", facilityId, invitee.EmailAddress).StatusAsync(204);
        var invitation = await FindInvitationAsync(facilityId, invitee.EmailAddress);
        var wrongToken = new { claimToken = Guid.NewGuid() };

        await invitee.PostAsync($"/api/invitations/{invitation.Id}/claim", wrongToken).StatusAsync(400);
        await invitee.PostAsync($"/api/invitations/{invitation.Id}/validate", wrongToken).StatusAsync(400);
        await invitee.PostAsync($"/api/invitations/{Guid.NewGuid()}/claim",
            new { claimToken = invitation.ClaimToken }).StatusAsync(400);
        (await invitee.PostAsync($"/api/invitations/{invitation.Id}/claim", new { claimToken = Guid.Empty })
            .InvalidFieldsAsync()).Must().BeSequenceEqual(["ClaimToken"]);
    }

    [Fact]
    public async Task InvitationCannotBeClaimedByAnAccountWithAnotherEmailAddress()
    {
        var manager = await RegisterAsync();
        var someoneElse = await RegisterAsync();
        var facilityId = await CreateFacilityAsync(manager);
        var invitedAddress = NewEmailAddress();
        await InviteAsync(manager, "owner", facilityId, invitedAddress).StatusAsync(204);

        await ClaimAsync(someoneElse, await FindInvitationAsync(facilityId, invitedAddress))
            .MessageAsync(400, "Invalid invitation");

        await someoneElse.GetAsync($"/api/facilities/{facilityId}").StatusAsync(404);
        (await FindInvitationAsync(facilityId, invitedAddress)).IsClaimed.Must().BeFalse();
    }

    [Fact]
    public async Task TenantWithAnAccountIsLinkedImmediatelyWithoutAnInvitation()
    {
        var manager = await RegisterAsync();
        var tenant = await RegisterAsync("Tara", "Tenant");
        var facilityId = await CreateFacilityAsync(manager);

        var created = await manager.PostAsync("/api/invitations/tenant", TenantRequest(facilityId, tenant.EmailAddress))
            .JsonAsync(201);

        created.Text("name").Must().Be("Tara Tenant");
        created.Text("startsAt").Must().Be("2024-01-01");
        created.Text("endsAt").Must().Be("2024-12-31");
        await tenant.GetAsync($"/api/facilities/{facilityId}").StatusAsync(200);
        (await WithDatabase(db => db.FacilityInvitations.AnyAsync(x => x.Facility.Id == facilityId))).Must().BeFalse();
        Api.Emails.SentTo(tenant.EmailAddress).Must().BeEmpty();
    }

    [Fact]
    public async Task TenantWithoutAnAccountClaimsTheTenancyAfterRegistering()
    {
        var manager = await RegisterAsync();
        var facilityId = await CreateFacilityAsync(manager);
        var emailAddress = NewEmailAddress();
        await SetTenantAsync(manager, facilityId, emailAddress);
        var tenant = await RegisterAsync(firstName: null, lastName: null, emailAddress);

        await ClaimAsync(tenant, await FindInvitationAsync(facilityId, emailAddress)).StatusAsync(204);

        var facility = await tenant.GetAsync($"/api/facilities/{facilityId}").JsonAsync(200);
        facility.GetProperty("isTenant").GetBoolean().Must().BeTrue();
        // Missing profile details are filled in from what the manager entered.
        var profile = await tenant.GetAsync("/api/users/current").JsonAsync(200);
        profile.Text("firstName").Must().Be("Grace");
        profile.Text("lastName").Must().Be("Hopper");
        profile.Text("phoneNumber").Must().Be("0800");
    }

    [Fact]
    public async Task ClaimingATenancyKeepsProfileDetailsThatAreAlreadySet()
    {
        var manager = await RegisterAsync();
        var facilityId = await CreateFacilityAsync(manager);
        var emailAddress = NewEmailAddress();
        await SetTenantAsync(manager, facilityId, emailAddress);
        var tenant = await RegisterAsync("Tara", null, emailAddress);

        await ClaimAsync(tenant, await FindInvitationAsync(facilityId, emailAddress)).StatusAsync(204);

        var profile = await tenant.GetAsync("/api/users/current").JsonAsync(200);
        profile.Text("firstName").Must().Be("Tara");
        profile.Text("lastName").Must().Be("Hopper");
    }

    [Fact]
    public async Task ANewTenantWithoutAnAccountIsEmailedAnInvitation()
    {
        var manager = await RegisterAsync("Mary", "Manager");
        var facilityId = await CreateFacilityAsync(manager);
        var emailAddress = NewEmailAddress();

        await SetTenantAsync(manager, facilityId, emailAddress);

        var invitation = await FindInvitationAsync(facilityId, emailAddress);
        invitation.IsClaimed.Must().BeFalse();
        var emails = Api.Emails.SentTo(emailAddress);
        emails.Must().HaveCount(1);
        var email = emails.Single();
        email.Content.Must().Contain("a Facility Tenant by Mary Manager.");
        AssertInvitationEmailContainsClaimDetails(email.Content, invitation);
    }

    [Fact]
    public async Task ReplacedTenantCannotClaimAStaleInvitation()
    {
        var manager = await RegisterAsync();
        var facilityId = await CreateFacilityAsync(manager);
        var previousTenant = NewEmailAddress();
        var currentTenant = await RegisterAsync();
        await SetTenantAsync(manager, facilityId, previousTenant);
        await SetTenantAsync(manager, facilityId, currentTenant.EmailAddress);
        var user = await RegisterAsync(emailAddress: previousTenant);

        await ClaimAsync(user, await FindInvitationAsync(facilityId, previousTenant))
            .MessageAsync(400, "Invalid invitation");

        await user.GetAsync($"/api/facilities/{facilityId}").StatusAsync(404);
        var facility = await currentTenant.GetAsync($"/api/facilities/{facilityId}").JsonAsync(200);
        facility.GetProperty("isTenant").GetBoolean().Must().BeTrue();
    }

    [Fact]
    public async Task ReplacedTenantLosesAccessToTheFacility()
    {
        var scenario = await CreateScenarioAsync();
        var newTenant = await RegisterAsync();

        await SetTenantAsync(scenario.Manager, scenario.FacilityId, newTenant.EmailAddress);

        await scenario.Tenant.GetAsync($"/api/facilities/{scenario.FacilityId}").StatusAsync(404);
        await newTenant.GetAsync($"/api/facilities/{scenario.FacilityId}").StatusAsync(200);
    }

    [Theory]
    [InlineData("manager")]
    [InlineData("owner")]
    public async Task TenantCannotInviteManagersAndOwners(string type)
    {
        var scenario = await CreateScenarioAsync();

        await InviteAsync(scenario.Tenant, type, scenario.FacilityId, scenario.Stranger.EmailAddress)
            .MessageAsync(403, "You cannot invite people to this facility");

        Api.Emails.SentTo(scenario.Stranger.EmailAddress).Must().BeEmpty();
        await scenario.Stranger.GetAsync($"/api/facilities/{scenario.FacilityId}").StatusAsync(404);
        (await WithDatabase(db => db.FacilityInvitations.AnyAsync(x =>
            x.Facility.Id == scenario.FacilityId && x.EmailAddress == scenario.Stranger.EmailAddress))).Must()
            .BeFalse();
    }

    [Fact]
    public async Task TenantCannotReplaceTheTenant()
    {
        var scenario = await CreateScenarioAsync();

        await scenario.Tenant.PostAsync("/api/invitations/tenant",
                TenantRequest(scenario.FacilityId, scenario.Stranger.EmailAddress))
            .MessageAsync(403, "You cannot set the tenant of this facility");

        await scenario.Tenant.GetAsync($"/api/facilities/{scenario.FacilityId}").StatusAsync(200);
        await scenario.Stranger.GetAsync($"/api/facilities/{scenario.FacilityId}").StatusAsync(404);
    }

    [Fact]
    public async Task StrangerCannotInviteAnyone()
    {
        var scenario = await CreateScenarioAsync();
        var emailAddress = NewEmailAddress();

        await InviteAsync(scenario.Stranger, "manager", scenario.FacilityId, emailAddress).StatusAsync(404);
        await InviteAsync(scenario.Stranger, "owner", scenario.FacilityId, emailAddress).StatusAsync(404);
        await scenario.Stranger.PostAsync("/api/invitations/tenant", TenantRequest(scenario.FacilityId, emailAddress))
            .StatusAsync(404);
        Api.Emails.SentTo(emailAddress).Must().BeEmpty();
    }

    [Fact]
    public async Task InvitationsAreForbiddenWhenTheAccountNoLongerExists()
    {
        var user = await RegisterDeletedUserAsync();

        await InviteAsync(user, "manager", Guid.NewGuid(), NewEmailAddress()).StatusAsync(403);
        await user.PostAsync("/api/invitations/tenant", TenantRequest(Guid.NewGuid(), NewEmailAddress()))
            .StatusAsync(403);
        await user.PostAsync($"/api/invitations/{Guid.NewGuid()}/claim", new { claimToken = Guid.NewGuid() })
            .StatusAsync(403);
    }

    [Fact]
    public async Task InvitationRequestsAreValidated()
    {
        var manager = await RegisterAsync();

        (await InviteAsync(manager, "manager", Guid.Empty, "nope").InvalidFieldsAsync()).Must()
            .BeSequenceEqual(["EmailAddress", "FacilityId"]);
        (await manager.PostAsync("/api/invitations/tenant", new { name = "", emailAddress = "" })
            .InvalidFieldsAsync()).Must()
            .BeSequenceEqual(["EmailAddress", "EndsAt", "FacilityId", "Name", "PaidAt", "StartsAt"]);
    }

    [Fact]
    public async Task OwnersAndManagersCanListResendAndRevokePendingInvitations()
    {
        var scenario = await CreateScenarioAsync();
        var invitee = await RegisterAsync();
        await InviteAsync(scenario.Manager, "owner", scenario.FacilityId, invitee.EmailAddress).StatusAsync(204);
        var original = await FindInvitationAsync(scenario.FacilityId, invitee.EmailAddress);
        var path = $"/api/invitations/facility/{scenario.FacilityId}";

        foreach (var member in new[] { scenario.Owner, scenario.Manager })
        {
            var list = await member.GetAsync(path).JsonAsync(200);
            var item = list.EnumerateArray().Single(x => x.Id() == original.Id);
            item.Text("status").Must().Be("Pending");
            item.Text("type").Must().Be("FacilityOwner");
            item.Text("emailAddress").Must().Be(invitee.EmailAddress);
            item.TryGetProperty("claimToken", out _).Must().BeFalse();
        }

        foreach (var member in new[] { scenario.Tenant, scenario.Stranger })
        {
            await member.GetAsync(path).StatusAsync(404);
            await member.PostAsync($"{path}/{original.Id}/resend", new { }).StatusAsync(404);
            await member.PostAsync($"{path}/{original.Id}/revoke", new { }).StatusAsync(404);
        }

        await scenario.Owner.PostAsync($"{path}/{original.Id}/resend", new { }).StatusAsync(204);
        var resent = await FindInvitationAsync(scenario.FacilityId, invitee.EmailAddress);
        Api.Emails.SentTo(invitee.EmailAddress).Must().HaveCount(2);
        AssertInvitationEmailContainsClaimDetails(Api.Emails.SentTo(invitee.EmailAddress).Last().Content, resent);
        await ValidateAsync(original).StatusAsync(400);
        await ClaimAsync(invitee, original).StatusAsync(400);
        await ValidateAsync(resent).StatusAsync(200);

        await scenario.Manager.PostAsync($"{path}/{original.Id}/revoke", new { }).StatusAsync(204);
        await ValidateAsync(resent).StatusAsync(400);
        await ClaimAsync(invitee, resent).StatusAsync(400);
        await scenario.Owner.PostAsync($"{path}/{original.Id}/resend", new { }).StatusAsync(409);
        await scenario.Owner.PostAsync($"{path}/{original.Id}/revoke", new { }).StatusAsync(409);

        var after = await scenario.Owner.GetAsync(path).JsonAsync(200);
        after.EnumerateArray().Single(x => x.Id() == original.Id).Text("status").Must().Be("Revoked");
    }

    private static Task<HttpResponseMessage> InviteAsync(ApiUser inviter, string type, Guid facilityId,
        string emailAddress) =>
        inviter.PostAsync($"/api/invitations/{type}", new { facilityId, emailAddress });

    private Task<HttpResponseMessage> ValidateAsync(FacilityInvitation invitation) =>
        Api.CreateClient().SendJsonAsync(HttpMethod.Post, $"/api/invitations/{invitation.Id}/validate",
            new { claimToken = invitation.ClaimToken });

    private static void AssertInvitationEmailContainsClaimDetails(string content, FacilityInvitation invitation)
    {
        content.Must().Contain(invitation.Id.ToString());
        content.Must().Contain(invitation.ClaimToken.ToString());
        content.Must().Contain("expires on");
        content.Must().Contain($"/api/invitations/{invitation.Id}/validate");
        content.Must().Contain($"/api/invitations/{invitation.Id}/claim");
        content.Must().Contain("claimToken");
    }
}
