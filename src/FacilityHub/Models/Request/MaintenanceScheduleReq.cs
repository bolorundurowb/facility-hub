using FacilityHub.Enums;

namespace FacilityHub.Models.Request;

public record MaintenanceScheduleReq(string TaskName, IssueCategory Category, IssuePriority Priority,
    int IntervalMonths, DateOnly StartDate);

public record MaintenancePauseReq(bool IsPaused);
