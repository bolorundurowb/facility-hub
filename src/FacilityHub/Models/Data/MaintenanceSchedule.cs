using FacilityHub.Enums;
using System.ComponentModel.DataAnnotations;

namespace FacilityHub.Models.Data;

public class MaintenanceSchedule : Entity
{
    public Guid FacilityId { get; private set; }
    public Facility Facility { get; private set; } = null!;
    [StringLength(256)]
    public string TaskName { get; private set; } = null!;
    public IssueCategory Category { get; private set; }
    public IssuePriority Priority { get; private set; }
    public int IntervalMonths { get; private set; }
    public DateOnly StartDate { get; private set; }
    public DateOnly NextDueDate { get; private set; }
    public bool IsPaused { get; private set; }
    public bool IsDeleted { get; private set; }

    private MaintenanceSchedule() { }

    public MaintenanceSchedule(Guid facilityId, string taskName, IssueCategory category, IssuePriority priority,
        int intervalMonths, DateOnly startDate)
    {
        FacilityId = facilityId;
        TaskName = taskName.Trim();
        Category = category;
        Priority = priority;
        IntervalMonths = intervalMonths;
        StartDate = NextDueDate = startDate;
    }

    public void SetPaused(bool paused) => IsPaused = paused;
    public void Delete() => IsDeleted = true;

    public void Advance(DateOnly occurrence)
    {
        if (NextDueDate != occurrence)
            return;

        // Keep the original day of the month even after a shorter month.
        var nextMonth = NextDueDate.AddMonths(IntervalMonths);
        NextDueDate = new DateOnly(nextMonth.Year, nextMonth.Month,
            Math.Min(StartDate.Day, DateTime.DaysInMonth(nextMonth.Year, nextMonth.Month)));
    }
}
