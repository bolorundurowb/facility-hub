using FacilityHub.Models.Request;
using FluentValidation;

namespace FacilityHub.Validators;

public class ReopenIssueReqValidator : AbstractValidator<ReopenIssueReq>
{
    public ReopenIssueReqValidator()
    {
        RuleFor(req => req.Reason)
            .NotEmpty()
            .WithMessage("Reason is required.")
            .MaximumLength(1024)
            .WithMessage("Reason must not exceed 1024 characters.");
    }
}
