using FacilityHub.Models.Request;
using FluentValidation;

namespace FacilityHub.Validators;

public class SetRentReqValidator : AbstractValidator<SetRentReq>
{
    public SetRentReqValidator()
    {
        RuleFor(x => x.Amount).GreaterThan(0).PrecisionScale(18, 2, true);
        RuleFor(x => x.Currency).NotEmpty().Matches("^[A-Za-z]{3}$")
            .WithMessage("Enter a three-letter currency code");
        RuleFor(x => x.DuePattern).IsInEnum();
    }
}
