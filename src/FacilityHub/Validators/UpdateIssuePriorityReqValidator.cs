using FacilityHub.Models.Request;
using FluentValidation;

namespace FacilityHub.Validators;

public class UpdateIssuePriorityReqValidator : AbstractValidator<UpdateIssuePriorityReq>
{
    public UpdateIssuePriorityReqValidator()
    {
        RuleFor(req => req.Priority)
            .NotNull()
            .WithMessage("Priority is required.")
            .IsInEnum()
            .WithMessage("Priority is invalid.");
    }
}
