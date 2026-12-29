using FacilityHub.Models.Request;
using FluentValidation;

namespace FacilityHub.Validators;

public class ReadyToRepairReqValidator : AbstractValidator<ReadyToRepairReq>
{
    public ReadyToRepairReqValidator()
    {
        RuleFor(req => req.RepairCosts!).SetValidator(new RepairCostsReqValidator());

        RuleFor(req => req.ScheduledRepairDate)
            .NotNull()
            .When(req => req.ScheduledRepairStartTime is not null || req.ScheduledRepairEndTime is not null)
            .WithMessage("A scheduled repair date is required when a start or end time is set.");

        RuleFor(req => req.ScheduledRepairDate)
            .Must((req, _) => WindowIsNotInThePast(req))
            .When(req => req.ScheduledRepairDate is not null)
            .WithMessage("The scheduled repair window cannot be in the past.");

        RuleFor(req => req.ScheduledRepairEndTime)
            .Must((req, end) => end >= req.ScheduledRepairStartTime)
            .When(req => req.ScheduledRepairStartTime is not null && req.ScheduledRepairEndTime is not null)
            .WithMessage("The scheduled repair end time cannot be before the start time.");
    }

    private static bool WindowIsNotInThePast(ReadyToRepairReq req)
    {
        var date = req.ScheduledRepairDate!.Value;
        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        if (date != today)
            return date > today;

        // A date without times covers the whole day, so today is still allowed.
        var time = req.ScheduledRepairStartTime ?? req.ScheduledRepairEndTime;
        if (time is null)
            return true;

        return date.ToDateTime(time.Value, DateTimeKind.Utc) >= DateTime.UtcNow;
    }
}
