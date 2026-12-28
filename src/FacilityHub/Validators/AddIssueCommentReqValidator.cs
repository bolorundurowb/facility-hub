using FacilityHub.Models.Request;
using FluentValidation;

namespace FacilityHub.Validators;

public class AddIssueCommentReqValidator : AbstractValidator<AddIssueCommentReq>
{
    public AddIssueCommentReqValidator()
    {
        RuleFor(req => req.Body)
            .NotEmpty()
            .WithMessage("Body is required.")
            .MaximumLength(4096)
            .WithMessage("Body must not exceed 4096 characters.");
    }
}
