using FacilityHub.Models.Request;
using FluentValidation;

namespace FacilityHub.Validators;

public class CreateFacilityUnitReqValidator : AbstractValidator<CreateFacilityUnitReq>
{
    public CreateFacilityUnitReqValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(256);
        RuleFor(x => x.Address).MaximumLength(1024);
        RuleFor(x => x.Location).SetValidator(new LocationDtoValidator()!).When(x => x.Location != null);
    }
}
