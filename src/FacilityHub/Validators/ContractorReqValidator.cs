using FacilityHub.Models.Request;
using FluentValidation;

namespace FacilityHub.Validators;

public class ContractorReqValidator : AbstractValidator<ContractorReq>
{
    public ContractorReqValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(256);
        RuleFor(x => x.PhoneNumber).NotEmpty().MaximumLength(25);
        RuleFor(x => x.Trade).NotEmpty().MaximumLength(100);
        RuleFor(x => x.EmailAddress).MaximumLength(256).EmailAddress()
            .When(x => !string.IsNullOrWhiteSpace(x.EmailAddress));
        RuleFor(x => x.Notes).MaximumLength(2048);
    }
}
