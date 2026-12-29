using FacilityHub.Models.Request;
using FluentValidation;

namespace FacilityHub.Validators;

public class CompleteRepairReqValidator : AbstractValidator<CompleteRepairReq>
{
    public CompleteRepairReqValidator()
    {
        RuleFor(x => x.RepairCosts!).SetValidator(new RepairCostsReqValidator());
    }
}
