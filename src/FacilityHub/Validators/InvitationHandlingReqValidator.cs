using FacilityHub.Models.Request;
using FluentValidation;

namespace FacilityHub.Validators;

public class InvitationHandlingReqValidator : AbstractValidator<InvitationHandlingReq>
{
    public InvitationHandlingReqValidator()
    {
        RuleFor(x => x.ClaimToken)
            .NotEqual(x => Guid.Empty)
            .WithMessage("A claim token is required");
    }
}
