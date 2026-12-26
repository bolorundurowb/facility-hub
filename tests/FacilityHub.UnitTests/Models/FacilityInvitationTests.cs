using FacilityHub.Enums;
using FacilityHub.Models.Data;

namespace FacilityHub.UnitTests.Models;

public class FacilityInvitationTests
{
    private readonly FacilityInvitation _invitation = new(TestData.Facility(), TestData.User(),
        FacilityInvitationType.FacilityManager, "grace@example.com");

    [Fact]
    public void New_invitation_is_unclaimed_and_valid_for_seven_days()
    {
        Assert.False(_invitation.IsClaimed);
        Assert.NotEqual(Guid.Empty, _invitation.ClaimToken);
        Assert.False(_invitation.IsExpired());
        Assert.Equal(DateTimeOffset.UtcNow.AddDays(7), _invitation.ExpiresAt, TimeSpan.FromMinutes(1));
    }

    [Fact]
    public void Invitation_expires_once_the_expiry_time_has_passed()
    {
        SetExpiry(DateTimeOffset.UtcNow.AddMinutes(-1));

        Assert.True(_invitation.IsExpired());
    }

    [Fact]
    public void Regenerating_the_claim_details_issues_a_new_token_and_renews_the_expiry()
    {
        var originalToken = _invitation.ClaimToken;
        SetExpiry(DateTimeOffset.UtcNow.AddDays(-1));

        _invitation.GenerateClaimDetails();

        Assert.NotEqual(originalToken, _invitation.ClaimToken);
        Assert.False(_invitation.IsExpired());
    }

    [Fact]
    public void Claimed_invitation_cannot_be_regenerated()
    {
        _invitation.Claim();

        Assert.True(_invitation.IsClaimed);
        Assert.Throws<InvalidOperationException>(_invitation.GenerateClaimDetails);
    }

    [Fact]
    public void Expire_makes_the_invitation_unusable()
    {
        _invitation.Expire();

        Assert.True(_invitation.IsExpired());
    }

    [Fact]
    public void Claim_does_not_check_the_expiry_itself()
    {
        SetExpiry(DateTimeOffset.UtcNow.AddDays(-1));

        _invitation.Claim();

        Assert.True(_invitation.IsClaimed);
    }

    private void SetExpiry(DateTimeOffset expiresAt) =>
        typeof(FacilityInvitation).GetProperty(nameof(FacilityInvitation.ExpiresAt))!.SetValue(_invitation, expiresAt);
}
