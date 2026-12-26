using FacilityHub.Models.DTOs;

namespace FacilityHub.UnitTests.Models;

public class FacilityTests
{
    [Fact]
    public void Creator_becomes_the_only_manager_and_not_an_owner()
    {
        var creator = TestData.User();

        var facility = TestData.Facility(creator);

        Assert.Same(creator, Assert.Single(facility.Managers));
        Assert.Empty(facility.Owners);
        Assert.Null(facility.Tenant);
    }

    [Fact]
    public void Location_is_stored_with_longitude_as_x_and_latitude_as_y()
    {
        var facility = TestData.Facility(location: new LocationDto { Longitude = 3.4, Latitude = 6.5 });

        Assert.NotNull(facility.Location);
        Assert.Equal(3.4, facility.Location.X);
        Assert.Equal(6.5, facility.Location.Y);
    }

    [Fact]
    public void Location_is_optional() => Assert.Null(TestData.Facility(location: null).Location);

    [Fact]
    public void AddManager_ignores_a_user_who_is_already_a_manager()
    {
        var creator = TestData.User();
        var facility = TestData.Facility(creator);

        facility.AddManager(creator);

        Assert.Single(facility.Managers);
    }

    [Fact]
    public void AddManager_ignores_an_owner()
    {
        var owner = TestData.User();
        var facility = TestData.Facility();
        facility.AddOwner(owner);

        facility.AddManager(owner);

        Assert.DoesNotContain(owner, facility.Managers);
        Assert.Contains(owner, facility.Owners);
    }

    [Fact]
    public void AddOwner_promotes_a_manager()
    {
        var creator = TestData.User();
        var facility = TestData.Facility(creator);

        facility.AddOwner(creator);

        Assert.Empty(facility.Managers);
        Assert.Same(creator, Assert.Single(facility.Owners));
    }

    [Fact]
    public void AddOwner_does_not_add_the_same_owner_twice()
    {
        var owner = TestData.User();
        var facility = TestData.Facility();

        facility.AddOwner(owner);
        facility.AddOwner(owner);

        Assert.Single(facility.Owners);
    }

    [Fact]
    public void SetTenant_replaces_the_current_tenant()
    {
        var facility = TestData.Facility();
        var first = facility.SetTenant(null, "First Tenant");

        var second = facility.SetTenant(null, "Second Tenant");

        Assert.NotSame(first, second);
        Assert.Same(second, facility.Tenant);
    }

    [Fact]
    public void SetTenant_starts_a_history_with_the_agreed_period()
    {
        var inviter = TestData.User();
        var facility = TestData.Facility();

        var tenant = facility.SetTenant(inviter, null, "Grace Hopper", "grace@example.com", null,
            TestData.TenancyStart, TestData.TenancyEnd, TestData.TenancyPaidAt);

        var period = Assert.Single(tenant.History);
        Assert.Equal(TestData.TenancyStart, period.PeriodStart);
        Assert.Equal(TestData.TenancyEnd, period.PeriodEnd);
        Assert.Equal(TestData.TenancyPaidAt, period.PaidAt);
        Assert.Same(inviter, tenant.CreatedBy);
        Assert.Null(tenant.User);
    }

    [Fact]
    public void Tenant_can_be_linked_to_a_user_account_later()
    {
        var user = TestData.User();
        var tenant = TestData.Facility().SetTenant(null);

        tenant.SetUser(user);

        Assert.Same(user, tenant.User);
    }

    [Fact]
    public void ReportIssue_files_the_issue_against_the_current_tenant()
    {
        var facility = TestData.Facility();
        var tenant = facility.SetTenant(TestData.User());

        var issue = facility.ReportIssue(DateTimeOffset.UtcNow, "Broken window", "Bedroom", null);

        Assert.Same(issue, Assert.Single(facility.Issues));
        Assert.Same(facility, issue.Facility);
        Assert.Same(tenant, issue.FiledBy);
    }
}
