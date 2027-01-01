using FacilityHub.Enums;

namespace FacilityHub.Models.Response;

public record MaintenanceScheduleRes(Guid Id, string TaskName, IssueCategory Category, IssuePriority Priority,
    int IntervalMonths, DateOnly StartDate, DateOnly NextDueDate, bool IsPaused);
