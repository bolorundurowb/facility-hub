using FacilityHub.Enums;
using FacilityHub.Models.Data;
using FacilityHub.Models.DTOs;

namespace FacilityHub.UnitTests;

internal static class TestData
{
    public static readonly DateOnly TenancyStart = new(2024, 1, 1);

    public static readonly DateOnly TenancyEnd = new(2024, 12, 31);

    public static readonly DateOnly TenancyPaidAt = new(2023, 12, 20);

    public static User User(string? firstName = "Ada", string? lastName = "Lovelace",
        string emailAddress = "ada@example.com") =>
        new(emailAddress, "correct-password", firstName, lastName) { Id = Guid.NewGuid() };

    public static Facility Facility(User? creator = null, LocationDto? location = null) =>
        new("Palm Court", creator ?? User(), "1 Marina Road", location) { Id = Guid.NewGuid() };

    public static Tenant SetTenant(this Facility facility, User? user, string name = "Grace Hopper") =>
        facility.SetTenant(User(), user, name, "grace@example.com", "0800", TenancyStart, TenancyEnd, TenancyPaidAt);

    public static Issue Issue(User? tenantUser = null, User? filer = null)
    {
        var facility = Facility();
        facility.SetTenant(tenantUser);
        return facility.ReportIssue(filer ?? tenantUser ?? facility.Managers.Single(),
            DateTimeOffset.UtcNow.AddHours(-1), "The tap leaks", "Kitchen", "Closed the valve",
            IssuePriority.Medium, IssueCategory.Plumbing);
    }
}
