using FacilityHub.Models.Request;
using FluentValidation;

namespace FacilityHub.Validators;

public class MaintenanceScheduleReqValidator : AbstractValidator<MaintenanceScheduleReq>
{
    public MaintenanceScheduleReqValidator()
    {
        RuleFor(x => x.TaskName).NotEmpty().MaximumLength(256);
        RuleFor(x => x.Category).IsInEnum();
        RuleFor(x => x.Priority).IsInEnum();
        RuleFor(x => x.IntervalMonths).InclusiveBetween(1, 120);
        RuleFor(x => x.StartDate).InclusiveBetween(new DateOnly(1900, 1, 1), new DateOnly(9900, 1, 1));
    }
}
