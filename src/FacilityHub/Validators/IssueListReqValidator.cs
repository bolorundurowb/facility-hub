using FacilityHub.Models.Request;
using FluentValidation;

namespace FacilityHub.Validators;

public class IssueListReqValidator : AbstractValidator<IssueListReq>
{
    public IssueListReqValidator()
    {
        RuleFor(req => req.Page)
            .GreaterThanOrEqualTo(1)
            .WithMessage("Page must be 1 or greater");

        RuleFor(req => req.PageSize)
            .InclusiveBetween(1, PagedReq.MaxPageSize)
            .WithMessage($"Page size must be between 1 and {PagedReq.MaxPageSize}");

        RuleFor(req => req.Search)
            .MaximumLength(4096)
            .WithMessage("Search must not exceed 4096 characters");

        RuleFor(req => req.Status)
            .IsInEnum()
            .When(req => req.Status != null)
            .WithMessage("Status is not valid");

        RuleFor(req => req.FacilityId)
            .Must(id => id != Guid.Empty)
            .When(req => req.FacilityId != null)
            .WithMessage("Facility ID is not valid");

        RuleFor(req => req.FiledTo)
            .GreaterThanOrEqualTo(req => req.FiledFrom!.Value)
            .When(req => req.FiledFrom != null && req.FiledTo != null)
            .WithMessage("The filed-to date cannot be before the filed-from date");
    }
}
