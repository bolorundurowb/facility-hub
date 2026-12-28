using FacilityHub.Enums;

namespace FacilityHub.Models.DTOs;

public record DashboardInsightsDto(
    int LeaseExpiryWindowDays,
    int OverdueThresholdDays,
    int ResolutionWindowDays,
    List<LeaseExpiryInsightDto> UpcomingLeaseExpiries,
    List<OpenIssueStatusInsightDto> OpenIssuesByStatus,
    double? AverageResolutionDays,
    int ClosedIssueCount);

public record LeaseExpiryInsightDto(Guid FacilityId, string FacilityName, string TenantName,
    DateOnly PeriodEnd, int DaysUntilExpiry);

public record OpenIssueStatusInsightDto(IssueStatus Status, List<OpenIssueInsightDto> Issues);

public record OpenIssueInsightDto(Guid IssueId, string Code, string FacilityName, int AgeDays,
    int DaysInStatus, bool IsOverdue);
