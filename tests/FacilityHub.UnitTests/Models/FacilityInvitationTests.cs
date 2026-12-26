using FacilityHub.Enums;
using FacilityHub.Models.Data;

namespace FacilityHub.UnitTests.Models;

public class FacilityInvitationTests
{
    private readonly FacilityInvitation _invitation = new(TestData.Facility(), TestData.User(),
        FacilityInvitationType.FacilityManager, "grace@example.com");

    [Fact]
    public void NewInvitationIsUnclaimedAndValidForSevenDays()
    {
        _invitation.IsClaimed.Must().BeFalse();
        _invitation.ClaimToken.Must().NotBeEmpty();
        _invitation.IsExpired().Must().BeFalse();
        _invitation.ExpiresAt.Must().BeWithin(TimeSpan.FromMinutes(1), DateTimeOffset.UtcNow.AddDays(7));
    }

    [Fact]
    public void InvitationExpiresOnceTheExpiryTimeHasPassed()
    {
        SetExpiry(DateTimeOffset.UtcNow.AddMinutes(-1));

        _invitation.IsExpired().Must().BeTrue();
    }

    [Fact]
    public void RegeneratingTheClaimDetailsIssuesANewTokenAndRenewsTheExpiry()
    {
        var originalToken = _invitation.ClaimToken;
        SetExpiry(DateTimeOffset.UtcNow.AddDays(-1));

        _invitation.GenerateClaimDetails();

        Ensure.Expression(_invitation.ClaimToken != originalToken);
        _invitation.IsExpired().Must().BeFalse();
    }

    [Fact]
    public void ClaimedInvitationCannotBeRegenerated()
    {
        _invitation.Claim();

        _invitation.IsClaimed.Must().BeTrue();
        Ensure.Throws<InvalidOperationException>(_invitation.GenerateClaimDetails);
    }

    [Fact]
    public void ExpireMakesTheInvitationUnusable()
    {
        _invitation.Expire();

        _invitation.IsExpired().Must().BeTrue();
    }

    [Fact]
    public void ClaimDoesNotCheckTheExpiryItself()
    {
        SetExpiry(DateTimeOffset.UtcNow.AddDays(-1));

        _invitation.Claim();

        _invitation.IsClaimed.Must().BeTrue();
    }

    private void SetExpiry(DateTimeOffset expiresAt) =>
        typeof(FacilityInvitation).GetProperty(nameof(FacilityInvitation.ExpiresAt))!.SetValue(_invitation, expiresAt);
}
