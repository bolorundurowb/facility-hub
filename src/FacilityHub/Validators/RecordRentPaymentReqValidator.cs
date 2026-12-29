using FacilityHub.Models.Request;
using FluentValidation;

namespace FacilityHub.Validators;

public class RecordRentPaymentReqValidator : AbstractValidator<RecordRentPaymentReq>
{
    public RecordRentPaymentReqValidator()
    {
        RuleFor(x => x.Amount).GreaterThan(0).PrecisionScale(18, 2, true);
        RuleFor(x => x.Date).NotEqual(DateOnly.MinValue)
            .LessThanOrEqualTo(_ => DateOnly.FromDateTime(DateTime.UtcNow));
    }
}
