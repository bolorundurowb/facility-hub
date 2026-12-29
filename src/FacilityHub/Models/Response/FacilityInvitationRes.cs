using FacilityHub.Enums;
using FacilityHub.Models.Data;

namespace FacilityHub.Models.Response;

public enum InvitationStatus { Pending, Claimed, Expired, Revoked }

public record FacilityInvitationRes(Guid Id, FacilityInvitationType Type, string EmailAddress,
    string InvitedBy, DateTimeOffset ExpiresAt, InvitationStatus Status)
{
    public static FacilityInvitationRes From(FacilityInvitation invitation)
    {
        var status = invitation.IsRevoked ? InvitationStatus.Revoked
            : invitation.IsClaimed ? InvitationStatus.Claimed
            : invitation.IsExpired() ? InvitationStatus.Expired
            : InvitationStatus.Pending;
        var inviter = invitation.InvitedBy.FullName();
        return new(invitation.Id, invitation.Type, invitation.EmailAddress,
            string.IsNullOrWhiteSpace(inviter) ? invitation.InvitedBy.EmailAddress : inviter,
            invitation.ExpiresAt, status);
    }
}
