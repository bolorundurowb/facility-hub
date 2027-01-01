using FacilityHub.Enums;
using FacilityHub.Extensions;
using FacilityHub.Helpers;
using FacilityHub.Models.Data;
using FacilityHub.Models.Email;
using FacilityHub.Models.Request;
using FacilityHub.Models.Response;
using FacilityHub.Services.Interfaces;
using MapsterMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FacilityHub.Controllers;

public class InvitationsController(
    IMapper mapper,
    IFacilityService facilityService,
    IUserService userService,
    IEmailService emailService)
    : ApiController(mapper)
{
    [HttpPost("manager")]
    [ProducesResponseType(204)]
    [ProducesResponseType(typeof(GenericRes), 403)]
    [ProducesResponseType(typeof(GenericRes), 404)]
    [ProducesResponseType(typeof(GenericRes), 409)]
    public Task<IActionResult> InviteManager([FromBody] FacilityInvitationReq req) =>
        InviteContributor(req, FacilityInvitationType.FacilityManager);

    [HttpPost("owner")]
    [ProducesResponseType(204)]
    [ProducesResponseType(typeof(GenericRes), 403)]
    [ProducesResponseType(typeof(GenericRes), 404)]
    [ProducesResponseType(typeof(GenericRes), 409)]
    public Task<IActionResult> InviteOwner([FromBody] FacilityInvitationReq req) =>
        InviteContributor(req, FacilityInvitationType.FacilityOwner);

    [HttpPost("tenant")]
    [ProducesResponseType(typeof(TenantRes), 201)]
    [ProducesResponseType(typeof(GenericRes), 403)]
    [ProducesResponseType(typeof(GenericRes), 404)]
    public async Task<IActionResult> InviteTenant([FromBody] SetFacilityTenantReq req)
    {
        var userId = User.GetCallerId();
        var inviter = await userService.FindById(userId);

        if (inviter == null)
            return Forbidden("User account not found");

        var facility = await facilityService.FindById(userId, req.FacilityId);

        if (facility == null)
            return NotFound("Facility not found");

        if (!await facilityService.IsOwnerOrManager(userId, facility.Id))
            return Forbidden("You cannot set the tenant of this facility");

        if (facility.IsArchived)
            return BadRequest("This facility is archived");

        if (facility.IsBuilding)
            return BadRequest("Tenancies must be assigned to individual units.");

        var user = await userService.FindByEmail(req.EmailAddress);
        try
        {
            var (tenant, invitation) = await facilityService.SetTenant(facility, inviter, user, req.Name,
                req.EmailAddress, req.PhoneNumber, req.StartsAt, req.EndsAt, req.PaidAt);

            if (invitation != null)
                await SendInvitationEmailAsync(req.EmailAddress, inviter, facility, invitation);

            var response = Mapper.Map<TenantRes>(tenant);
            response.Periods = Mapper.Map<List<TenancyPeriodRes>>(tenant.History);
            return Created(response);
        }
        catch (DbUpdateConcurrencyException)
        {
            return Conflict("The tenancy has changed. Reload the facility and try again.");
        }
    }

    [AllowAnonymous]
    [HttpPost("{invitationId:guid}/validate")]
    [ProducesResponseType(204)]
    [ProducesResponseType(typeof(GenericRes), 403)]
    [ProducesResponseType(typeof(GenericRes), 404)]
    public async Task<IActionResult> ValidateInvitation(Guid invitationId, [FromBody] InvitationHandlingReq handlingReq)
    {
        var invitation = await facilityService.FindInvitationById(invitationId);

        if (invitation == null || invitation.ClaimToken != handlingReq.ClaimToken || !invitation.IsPending())
            return BadRequest("Invalid invitation");

        return Ok("Invitation valid");
    }

    [HttpPost("{invitationId:guid}/claim")]
    [ProducesResponseType(204)]
    [ProducesResponseType(typeof(GenericRes), 403)]
    [ProducesResponseType(typeof(GenericRes), 404)]
    public async Task<IActionResult> ClaimInvitation(Guid invitationId, [FromBody] InvitationHandlingReq handlingReq)
    {
        var userId = User.GetCallerId();
        var user = await userService.FindById(userId);

        if (user == null)
            return Forbidden("User account not found");

        var invitation = await facilityService.FindInvitationById(invitationId);

        if (invitation == null || invitation.ClaimToken != handlingReq.ClaimToken || !invitation.IsPending() ||
            !user.EmailAddress.EmailEquals(invitation.EmailAddress))
            return BadRequest("Invalid invitation");

        if (invitation.Type == FacilityInvitationType.FacilityTenant &&
            (invitation.Facility.Tenant == null ||
             !invitation.Facility.Tenant.EmailAddress.EmailEquals(invitation.EmailAddress)))
            return BadRequest("Invalid invitation");

        try
        {
            await facilityService.ClaimInvitation(invitation, user);
        }
        catch (DbUpdateConcurrencyException)
        {
            return Conflict("The invitation has changed. Try again.");
        }

        return NoContent();
    }

    [HttpGet("facility/{facilityId:guid}")]
    public async Task<IActionResult> ListInvitations(Guid facilityId)
    {
        var userId = User.GetCallerId();
        if (!await facilityService.IsOwnerOrManager(userId, facilityId))
            return NotFound("Facility not found");

        var invitations = await facilityService.GetInvitations(userId, facilityId);
        return Ok(invitations.Select(FacilityInvitationRes.From).ToList());
    }

    [HttpPost("facility/{facilityId:guid}/{invitationId:guid}/resend")]
    public Task<IActionResult> ResendInvitation(Guid facilityId, Guid invitationId) =>
        ManageInvitation(facilityId, invitationId, true);

    [HttpPost("facility/{facilityId:guid}/{invitationId:guid}/revoke")]
    public Task<IActionResult> RevokeInvitation(Guid facilityId, Guid invitationId) =>
        ManageInvitation(facilityId, invitationId, false);

    [NonAction]
    private async Task<IActionResult> ManageInvitation(Guid facilityId, Guid invitationId, bool resend)
    {
        var invitation = await facilityService.FindManagedInvitation(User.GetCallerId(), facilityId, invitationId);
        if (invitation == null)
            return NotFound("Invitation not found");

        if (!invitation.IsPending())
            return Conflict("Only pending invitations can be managed");

        if (resend && invitation.Facility.IsArchived)
            return BadRequest("This facility is archived");

        try
        {
            if (resend)
            {
                await facilityService.ResendInvitation(invitation);
                await SendInvitationEmailAsync(invitation.EmailAddress, invitation.InvitedBy,
                    invitation.Facility, invitation);
            }
            else
            {
                await facilityService.RevokeInvitation(invitation);
            }
        }
        catch (DbUpdateConcurrencyException)
        {
            return Conflict("The invitation has changed. Try again.");
        }

        return NoContent();
    }

    #region Private Helpers

    [NonAction]
    private async Task<IActionResult> InviteContributor(FacilityInvitationReq req,
        FacilityInvitationType invitationType)
    {
        var userId = User.GetCallerId();
        var user = await userService.FindById(userId);

        if (user == null)
            return Forbidden("User account not found");

        var facility = await facilityService.FindById(userId, req.FacilityId);

        if (facility == null)
            return NotFound("Facility not found");

        if (!await facilityService.IsOwnerOrManager(userId, facility.Id))
            return Forbidden("You cannot invite people to this facility");

        if (facility.IsArchived)
            return BadRequest("This facility is archived");

        try
        {
            var invitation = await facilityService.InviteContributor(facility, user, invitationType, req.EmailAddress);
            if (invitation == null)
                return Conflict("This invitation has already been claimed");

            await SendInvitationEmailAsync(req.EmailAddress, user, facility, invitation);
            return NoContent();
        }
        catch (DbUpdateConcurrencyException)
        {
            return Conflict("The invitation has changed. Try again.");
        }
    }

    [NonAction]
    private async Task SendInvitationEmailAsync(string emailAddress, User inviter, Facility facility,
        FacilityInvitation invitation)
    {
        var invitationTypeString = invitation.Type switch
        {
            FacilityInvitationType.FacilityManager => "Facility Manager",
            FacilityInvitationType.FacilityOwner => "Facility Owner",
            _ => "Facility Tenant"
        };

        var recipient = new EmailRecipient(emailAddress);
        var emailMessage = await EmailTemplateHelpers.GetFacilityContributorInvitationEmailAsync(null,
            inviter.FullName(), facility.Name, invitationTypeString, invitation.Id, invitation.ClaimToken,
            invitation.ExpiresAt);
        await emailService.SendAsync(recipient, emailMessage);
    }

    #endregion
}
