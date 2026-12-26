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
    public async Task Invited_contributor_can_validate_and_claim_the_invitation(string type, string emailedRole,
        FacilityInvitationType storedType)
    {
        var manager = await RegisterAsync("Mary", "Manager");
        var invitee = await RegisterAsync();
        var facilityId = await CreateFacilityAsync(manager);

        await InviteAsync(manager, type, facilityId, invitee.EmailAddress).StatusAsync(204);

        var email = Assert.Single(Api.Emails.SentTo(invitee.EmailAddress));
        Assert.Contains($"a {emailedRole} by Mary Manager.", email.Content);
        var invitation = await FindInvitationAsync(facilityId, invitee.EmailAddress);
        AssertInvitationEmailContainsClaimDetails(email.Content, invitation);
        Assert.Equal(storedType, invitation.Type);
        await ValidateAsync(invitation).MessageAsync(200, "Invitation valid");
        await invitee.GetAsync($"/api/facilities/{facilityId}").StatusAsync(404);

        await ClaimAsync(invitee, invitation).StatusAsync(204);

        await invitee.GetAsync($"/api/facilities/{facilityId}").StatusAsync(200);
        await ValidateAsync(invitation).MessageAsync(400, "Invalid invitation");
        await ClaimAsync(invitee, invitation).MessageAsync(400, "Invalid invitation");
    }

    [Fact]
    public async Task Invitation_email_contains_what_is_needed_to_claim_it()
    {
        var manager = await RegisterAsync();
        var emailAddress = NewEmailAddress();
        var facilityId = await CreateFacilityAsync(manager);

        await InviteAsync(manager, "manager", facilityId, emailAddress).StatusAsync(204);

        var email = Assert.Single(Api.Emails.SentTo(emailAddress));
        var invitation = await FindInvitationAsync(facilityId, emailAddress);
        AssertInvitationEmailContainsClaimDetails(email.Content, invitation);
    }

    [Fact]
    public async Task Inviting_again_replaces_the_token_of_an_unclaimed_invitation()
    {
        var manager = await RegisterAsync();
        var invitee = await RegisterAsync();
        var facilityId = await CreateFacilityAsync(manager);
        await InviteAsync(manager, "manager", facilityId, invitee.EmailAddress).StatusAsync(204);
        var first = await FindInvitationAsync(facilityId, invitee.EmailAddress);

        await InviteAsync(manager, "manager", facilityId, invitee.EmailAddress.ToUpperInvariant()).StatusAsync(204);

        var second = await FindInvitationAsync(facilityId, invitee.EmailAddress);
        Assert.Equal(first.Id, second.Id);
        await ClaimAsync(invitee, first).StatusAsync(400);
        await ClaimAsync(invitee, second).StatusAsync(204);
    }

    [Fact]
    public async Task Inviting_someone_who_already_claimed_is_a_conflict()
    {
        var scenario = await CreateScenarioAsync();
        var invitation = await FindInvitationAsync(scenario.FacilityId, scenario.Owner.EmailAddress);
        var claimToken = invitation.ClaimToken;
        var expiresAt = invitation.ExpiresAt;

        await InviteAsync(scenario.Manager, "owner", scenario.FacilityId, scenario.Owner.EmailAddress)
            .MessageAsync(409, "This invitation has already been claimed");

        var unchanged = await FindInvitationAsync(scenario.FacilityId, scenario.Owner.EmailAddress);
        Assert.True(unchanged.IsClaimed);
        Assert.Equal(claimToken, unchanged.ClaimToken);
        Assert.Equal(expiresAt, unchanged.ExpiresAt);
        Assert.Single(Api.Emails.SentTo(scenario.Owner.EmailAddress));
    }

    [Fact]
    public async Task Expired_invitation_cannot_be_validated_or_claimed()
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
    public async Task Invitation_needs_the_right_id_and_token()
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
        Assert.Equal(["ClaimToken"],
            await invitee.PostAsync($"/api/invitations/{invitation.Id}/claim", new { claimToken = Guid.Empty })
                .InvalidFieldsAsync());
    }

    [Fact]
    public async Task Invitation_cannot_be_claimed_by_an_account_with_another_email_address()
    {
        var manager = await RegisterAsync();
        var someoneElse = await RegisterAsync();
        var facilityId = await CreateFacilityAsync(manager);
        var invitedAddress = NewEmailAddress();
        await InviteAsync(manager, "owner", facilityId, invitedAddress).StatusAsync(204);

        await ClaimAsync(someoneElse, await FindInvitationAsync(facilityId, invitedAddress))
            .MessageAsync(400, "Invalid invitation");

        await someoneElse.GetAsync($"/api/facilities/{facilityId}").StatusAsync(404);
        Assert.False((await FindInvitationAsync(facilityId, invitedAddress)).IsClaimed);
    }

    [Fact]
    public async Task Tenant_with_an_account_is_linked_immediately_without_an_invitation()
    {
        var manager = await RegisterAsync();
        var tenant = await RegisterAsync("Tara", "Tenant");
        var facilityId = await CreateFacilityAsync(manager);

        var created = await manager.PostAsync("/api/invitations/tenant", TenantRequest(facilityId, tenant.EmailAddress))
            .JsonAsync(201);

        Assert.Equal("Tara Tenant", created.Text("name"));
        Assert.Equal("2024-01-01", created.Text("startsAt"));
        Assert.Equal("2024-12-31", created.Text("endsAt"));
        await tenant.GetAsync($"/api/facilities/{facilityId}").StatusAsync(200);
        Assert.False(await WithDatabase(db => db.FacilityInvitations.AnyAsync(x => x.Facility.Id == facilityId)));
        Assert.Empty(Api.Emails.SentTo(tenant.EmailAddress));
    }

    [Fact]
    public async Task Tenant_without_an_account_claims_the_tenancy_after_registering()
    {
        var manager = await RegisterAsync();
        var facilityId = await CreateFacilityAsync(manager);
        var emailAddress = NewEmailAddress();
        await SetTenantAsync(manager, facilityId, emailAddress);
        var tenant = await RegisterAsync(firstName: null, lastName: null, emailAddress);

        await ClaimAsync(tenant, await FindInvitationAsync(facilityId, emailAddress)).StatusAsync(204);

        var facility = await tenant.GetAsync($"/api/facilities/{facilityId}").JsonAsync(200);
        Assert.True(facility.GetProperty("isTenant").GetBoolean());
        // Missing profile details are filled in from what the manager entered.
        var profile = await tenant.GetAsync("/api/users/current").JsonAsync(200);
        Assert.Equal("Grace", profile.Text("firstName"));
        Assert.Equal("Hopper", profile.Text("lastName"));
        Assert.Equal("0800", profile.Text("phoneNumber"));
    }

    [Fact]
    public async Task Claiming_a_tenancy_keeps_profile_details_that_are_already_set()
    {
        var manager = await RegisterAsync();
        var facilityId = await CreateFacilityAsync(manager);
        var emailAddress = NewEmailAddress();
        await SetTenantAsync(manager, facilityId, emailAddress);
        var tenant = await RegisterAsync("Tara", null, emailAddress);

        await ClaimAsync(tenant, await FindInvitationAsync(facilityId, emailAddress)).StatusAsync(204);

        var profile = await tenant.GetAsync("/api/users/current").JsonAsync(200);
        Assert.Equal("Tara", profile.Text("firstName"));
        Assert.Equal("Hopper", profile.Text("lastName"));
    }

    [Fact]
    public async Task A_new_tenant_without_an_account_is_emailed_an_invitation()
    {
        var manager = await RegisterAsync("Mary", "Manager");
        var facilityId = await CreateFacilityAsync(manager);
        var emailAddress = NewEmailAddress();

        await SetTenantAsync(manager, facilityId, emailAddress);

        var invitation = await FindInvitationAsync(facilityId, emailAddress);
        Assert.False(invitation.IsClaimed);
        var email = Assert.Single(Api.Emails.SentTo(emailAddress));
        Assert.Contains("a Facility Tenant by Mary Manager.", email.Content);
        AssertInvitationEmailContainsClaimDetails(email.Content, invitation);
    }

    [Fact]
    public async Task Replaced_tenant_cannot_claim_a_stale_invitation()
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
        Assert.True(facility.GetProperty("isTenant").GetBoolean());
    }

    [Fact]
    public async Task Replaced_tenant_loses_access_to_the_facility()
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
    public async Task Tenant_cannot_invite_managers_and_owners(string type)
    {
        var scenario = await CreateScenarioAsync();

        await InviteAsync(scenario.Tenant, type, scenario.FacilityId, scenario.Stranger.EmailAddress)
            .MessageAsync(403, "You cannot invite people to this facility");

        Assert.Empty(Api.Emails.SentTo(scenario.Stranger.EmailAddress));
        await scenario.Stranger.GetAsync($"/api/facilities/{scenario.FacilityId}").StatusAsync(404);
        Assert.False(await WithDatabase(db => db.FacilityInvitations.AnyAsync(x =>
            x.Facility.Id == scenario.FacilityId && x.EmailAddress == scenario.Stranger.EmailAddress)));
    }

    [Fact]
    public async Task Tenant_cannot_replace_the_tenant()
    {
        var scenario = await CreateScenarioAsync();

        await scenario.Tenant.PostAsync("/api/invitations/tenant",
                TenantRequest(scenario.FacilityId, scenario.Stranger.EmailAddress))
            .MessageAsync(403, "You cannot set the tenant of this facility");

        await scenario.Tenant.GetAsync($"/api/facilities/{scenario.FacilityId}").StatusAsync(200);
        await scenario.Stranger.GetAsync($"/api/facilities/{scenario.FacilityId}").StatusAsync(404);
    }

    [Fact]
    public async Task Stranger_cannot_invite_anyone()
    {
        var scenario = await CreateScenarioAsync();
        var emailAddress = NewEmailAddress();

        await InviteAsync(scenario.Stranger, "manager", scenario.FacilityId, emailAddress).StatusAsync(404);
        await InviteAsync(scenario.Stranger, "owner", scenario.FacilityId, emailAddress).StatusAsync(404);
        await scenario.Stranger.PostAsync("/api/invitations/tenant", TenantRequest(scenario.FacilityId, emailAddress))
            .StatusAsync(404);
        Assert.Empty(Api.Emails.SentTo(emailAddress));
    }

    [Fact]
    public async Task Invitations_are_forbidden_when_the_account_no_longer_exists()
    {
        var user = await RegisterDeletedUserAsync();

        await InviteAsync(user, "manager", Guid.NewGuid(), NewEmailAddress()).StatusAsync(403);
        await user.PostAsync("/api/invitations/tenant", TenantRequest(Guid.NewGuid(), NewEmailAddress()))
            .StatusAsync(403);
        await user.PostAsync($"/api/invitations/{Guid.NewGuid()}/claim", new { claimToken = Guid.NewGuid() })
            .StatusAsync(403);
    }

    [Fact]
    public async Task Invitation_requests_are_validated()
    {
        var manager = await RegisterAsync();

        Assert.Equal(["EmailAddress", "FacilityId"],
            await InviteAsync(manager, "manager", Guid.Empty, "nope").InvalidFieldsAsync());
        Assert.Equal(["EmailAddress", "EndsAt", "FacilityId", "Name", "PaidAt", "StartsAt"],
            await manager.PostAsync("/api/invitations/tenant", new { name = "", emailAddress = "" })
                .InvalidFieldsAsync());
    }

    private static Task<HttpResponseMessage> InviteAsync(ApiUser inviter, string type, Guid facilityId,
        string emailAddress) =>
        inviter.PostAsync($"/api/invitations/{type}", new { facilityId, emailAddress });

    private Task<HttpResponseMessage> ValidateAsync(FacilityInvitation invitation) =>
        Api.CreateClient().SendJsonAsync(HttpMethod.Post, $"/api/invitations/{invitation.Id}/validate",
            new { claimToken = invitation.ClaimToken });

    private static void AssertInvitationEmailContainsClaimDetails(string content, FacilityInvitation invitation)
    {
        Assert.Contains(invitation.Id.ToString(), content);
        Assert.Contains(invitation.ClaimToken.ToString(), content);
        Assert.Contains("expires on", content);
        Assert.Contains($"/api/invitations/{invitation.Id}/validate", content);
        Assert.Contains($"/api/invitations/{invitation.Id}/claim", content);
        Assert.Contains("claimToken", content);
    }
}
