using FacilityHub.Models.Request;
using FluentValidation;

namespace FacilityHub.Validators;

public class RenewTenancyReqValidator : AbstractValidator<RenewTenancyReq>
{
    public RenewTenancyReqValidator()
    {
        RuleFor(x => x.StartsAt).NotEqual(DateOnly.MinValue);
        RuleFor(x => x.EndsAt).GreaterThan(x => x.StartsAt);
    }
}
