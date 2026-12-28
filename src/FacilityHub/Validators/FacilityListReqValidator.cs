using FacilityHub.Models.Request;
using FluentValidation;

namespace FacilityHub.Validators;

public class FacilityListReqValidator : AbstractValidator<FacilityListReq>
{
    public FacilityListReqValidator()
    {
        RuleFor(req => req.Page)
            .GreaterThanOrEqualTo(1)
            .WithMessage("Page must be 1 or greater");

        RuleFor(req => req.PageSize)
            .InclusiveBetween(1, PagedReq.MaxPageSize)
            .WithMessage($"Page size must be between 1 and {PagedReq.MaxPageSize}");

        RuleFor(req => req.Search)
            .MaximumLength(1024)
            .WithMessage("Search must not exceed 1024 characters");

        RuleFor(req => req.Role)
            .IsInEnum()
            .When(req => req.Role != null)
            .WithMessage("Role must be rented, owned or managed");
    }
}
