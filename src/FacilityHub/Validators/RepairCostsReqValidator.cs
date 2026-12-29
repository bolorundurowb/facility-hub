using FacilityHub.Models.Request;
using FluentValidation;

namespace FacilityHub.Validators;

public class RepairCostsReqValidator : AbstractValidator<RepairCostsReq>
{
    public RepairCostsReqValidator()
    {
        RuleFor(x => x.EstimatedCost).GreaterThanOrEqualTo(0).PrecisionScale(18, 2, true);
        RuleFor(x => x.ActualCost).GreaterThanOrEqualTo(0).PrecisionScale(18, 2, true);
        RuleFor(x => x.CostCurrency).NotEmpty()
            .When(x => x.EstimatedCost.HasValue || x.ActualCost.HasValue);
        RuleFor(x => x.CostCurrency).Matches("^[A-Za-z]{3}$").When(x => x.CostCurrency is not null);
    }
}
