using FacilityHub.DataContext;
using FacilityHub.Enums;
using FacilityHub.Models.DTOs;
using FacilityHub.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace FacilityHub.Services.Implementations;

public class StatisticService(FacilityHubDbContext dbContext) : IStatisticService
{
    private const int LeaseExpiryWindowDays = 60;
    private const int OverdueThresholdDays = 7;
    private const int ResolutionWindowDays = 90;

    private static readonly IssueStatus[] OpenStatuses =
        [IssueStatus.Filed, IssueStatus.Validated, IssueStatus.RepairScheduled, IssueStatus.Repaired];

    public async Task<StatisticsDto> Get(Guid userId)
    {
        var facQuery = dbContext.Facilities.AsNoTracking();
        var issQuery = dbContext.Issues.AsNoTracking();

        var rented = await facQuery.Where(x => !x.IsArchived && x.Tenant!.User!.Id == userId).CountAsync();
        var owned = await facQuery.Where(x => !x.IsArchived && x.Owners.Any(y => y.Id == userId)).CountAsync();
        var managed = await facQuery.Where(x => !x.IsArchived && x.Managers.Any(y => y.Id == userId)).CountAsync();

        var issuesFiled = await issQuery.Where(x => x.Filer!.Id == userId).CountAsync();
        var issuesManaged = await issQuery.Where(x =>
            x.Facility.Managers.Any(y => y.Id == userId) || x.Facility.Owners.Any(y => y.Id == userId)).CountAsync();
        var issuesResolved = await issQuery.Where(x =>
            (x.Status == IssueStatus.Closed || x.Status == IssueStatus.Duplicate)
            && (x.Facility.Managers.Any(y => y.Id == userId)
                || x.Facility.Owners.Any(y => y.Id == userId)))
            .CountAsync();

        return new StatisticsDto(rented, owned, managed, issuesFiled, issuesManaged, issuesResolved);
    }

    public async Task<DashboardInsightsDto> GetInsights(Guid userId, DateTimeOffset asOf)
    {
        var today = DateOnly.FromDateTime(asOf.UtcDateTime);
        var facilities = dbContext.Facilities.AsNoTracking()
            .Where(x => !x.IsArchived &&
                        (x.Owners.Any(y => y.Id == userId) || x.Managers.Any(y => y.Id == userId)
                         || x.Tenant!.User!.Id == userId));

        var tenancies = await facilities
            .Where(x => x.Tenant != null && x.Tenant.EndedAt == null)
            .Select(x => new { x.Id, x.Name, TenantName = x.Tenant!.Name, x.Tenant.History })
            .ToListAsync();

        // Tenancy history and issue logs are JSON columns. Read only the caller's relevant data before
        // selecting the current period and latest status transition.
        var expiryLimit = today.AddDays(LeaseExpiryWindowDays);
        var expiries = tenancies
            .Select(x => new { Facility = x, CurrentPeriod = x.History.MaxBy(y => y.CreatedAt) })
            .Where(x => x.CurrentPeriod != null && x.CurrentPeriod.PeriodEnd >= today
                                               && x.CurrentPeriod.PeriodEnd <= expiryLimit)
            .Select(x => new LeaseExpiryInsightDto(x.Facility.Id, x.Facility.Name, x.Facility.TenantName,
                x.CurrentPeriod!.PeriodEnd, x.CurrentPeriod.PeriodEnd.DayNumber - today.DayNumber))
            .OrderBy(x => x.PeriodEnd)
            .ThenBy(x => x.FacilityName)
            .ThenBy(x => x.FacilityId)
            .ToList();

        // A connected tenant may see issues they filed or that were filed against their tenancy,
        // but must not see issues belonging to a previous tenant.
        var issues = await dbContext.Issues.AsNoTracking()
            .Where(x => facilities.Any(y => y.Id == x.Facility.Id) && x.Status != IssueStatus.Duplicate)
            .Where(x => x.Facility.Owners.Any(y => y.Id == userId)
                        || x.Facility.Managers.Any(y => y.Id == userId)
                        || x.Filer!.Id == userId || x.FiledBy!.User!.Id == userId)
            .Select(x => new { x.Id, x.Code, FacilityName = x.Facility.Name, x.Status, x.FiledAt, x.Log })
            .ToListAsync();

        var openIssues = OpenStatuses.Select(status => new OpenIssueStatusInsightDto(status, issues
            .Where(x => x.Status == status)
            .Select(x =>
            {
                var statusSince = x.Log.Where(y => y.TransitionedTo == status)
                    .MaxBy(y => y.LoggedAt)?.LoggedAt ?? x.FiledAt;
                var age = WholeDays(asOf - x.FiledAt);
                var statusAge = WholeDays(asOf - statusSince);
                var overdue = status is IssueStatus.Filed or IssueStatus.Validated
                              && statusAge >= OverdueThresholdDays;

                return new OpenIssueInsightDto(x.Id, x.Code, x.FacilityName, age, statusAge, overdue);
            })
            .OrderByDescending(x => x.DaysInStatus)
            .ThenByDescending(x => x.AgeDays)
            .ThenBy(x => x.IssueId)
            .ToList())).ToList();

        var resolutionStart = asOf.AddDays(-ResolutionWindowDays);
        var resolutionTimes = issues.Where(x => x.Status == IssueStatus.Closed)
            .Select(x => new
            {
                x.FiledAt,
                ClosedAt = x.Log.Where(y => y.TransitionedTo == IssueStatus.Closed).MaxBy(y => y.LoggedAt)?.LoggedAt
            })
            .Where(x => x.ClosedAt != null && x.ClosedAt >= resolutionStart
                        && x.ClosedAt <= asOf && x.ClosedAt >= x.FiledAt)
            .Select(x => (x.ClosedAt!.Value - x.FiledAt).TotalDays)
            .ToList();

        var averageResolutionDays = resolutionTimes.Count == 0
            ? (double?)null
            : Math.Round(resolutionTimes.Average(), 1);

        return new DashboardInsightsDto(LeaseExpiryWindowDays, OverdueThresholdDays, ResolutionWindowDays,
            expiries, openIssues, averageResolutionDays, resolutionTimes.Count);
    }

    private static int WholeDays(TimeSpan duration) => Math.Max(0, duration.Days);
}
