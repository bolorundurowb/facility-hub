using FacilityHub.Enums;
using FacilityHub.Models.DTOs;

namespace FacilityHub.UnitTests.Models;

public class FacilityTests
{
    [Fact]
    public void CreatorBecomesTheOnlyManagerAndNotAnOwner()
    {
        var creator = TestData.User();

        var facility = TestData.Facility(creator);

        facility.Managers.Must().HaveCount(1);
        facility.Managers.Single().Must().Be(creator);
        facility.Owners.Must().BeEmpty();
        facility.Tenant.Must().BeNull();
    }

    [Fact]
    public void LocationIsStoredWithLongitudeAsXAndLatitudeAsY()
    {
        var facility = TestData.Facility(location: new LocationDto { Longitude = 3.4, Latitude = 6.5 });

        facility.Location.VerifyNullable().NotBeNull();
        facility.Location!.X.Must().Be(3.4);
        facility.Location.Y.Must().Be(6.5);
    }

    [Fact]
    public void LocationIsOptional() => TestData.Facility(location: null).Location.VerifyNullable().BeNull();

    [Fact]
    public void AddManagerIgnoresAUserWhoIsAlreadyAManager()
    {
        var creator = TestData.User();
        var facility = TestData.Facility(creator);

        facility.AddManager(creator);

        facility.Managers.Must().HaveCount(1);
    }

    [Fact]
    public void AddManagerIgnoresAnOwner()
    {
        var owner = TestData.User();
        var facility = TestData.Facility();
        facility.AddOwner(owner);

        facility.AddManager(owner);

        facility.Managers.Must().NotContain(owner);
        facility.Owners.Must().Contain(owner);
    }

    [Fact]
    public void AddOwnerPromotesAManager()
    {
        var creator = TestData.User();
        var facility = TestData.Facility(creator);

        facility.AddOwner(creator);

        facility.Managers.Must().BeEmpty();
        facility.Owners.Must().HaveCount(1);
        facility.Owners.Single().Must().Be(creator);
    }

    [Fact]
    public void AddOwnerDoesNotAddTheSameOwnerTwice()
    {
        var owner = TestData.User();
        var facility = TestData.Facility();

        facility.AddOwner(owner);
        facility.AddOwner(owner);

        facility.Owners.Must().HaveCount(1);
    }

    [Fact]
    public void SetTenantReplacesTheCurrentTenant()
    {
        var facility = TestData.Facility();
        var first = facility.SetTenant(null, "First Tenant");

        var second = facility.SetTenant(null, "Second Tenant");

        ReferenceEquals(first, second).Must().BeFalse();
        facility.Tenant.Must().Be(second);
    }

    [Fact]
    public void SetTenantStartsAHistoryWithTheAgreedPeriod()
    {
        var inviter = TestData.User();
        var facility = TestData.Facility();

        var tenant = facility.SetTenant(inviter, null, "Grace Hopper", "grace@example.com", null,
            TestData.TenancyStart, TestData.TenancyEnd, TestData.TenancyPaidAt);

        tenant.History.Must().HaveCount(1);
        var period = tenant.History.Single();
        period.PeriodStart.Must().Be(TestData.TenancyStart);
        period.PeriodEnd.Must().Be(TestData.TenancyEnd);
        period.PaidAt.Must().Be(TestData.TenancyPaidAt);
        tenant.CreatedBy.Must().Be(inviter);
        tenant.User.Must().BeNull();
    }

    [Fact]
    public void TenantCanBeLinkedToAUserAccountLater()
    {
        var user = TestData.User();
        var tenant = TestData.Facility().SetTenant(null);

        tenant.SetUser(user);

        tenant.User.Must().Be(user);
    }

    [Fact]
    public void UpdateDetailsChangesTheNameAddressAndLocation()
    {
        var facility = TestData.Facility(location: new LocationDto { Longitude = 3.4, Latitude = 6.5 });

        facility.UpdateDetails("Cedar Court", "2 Marina Road", new LocationDto { Longitude = 3.5, Latitude = 6.6 });

        facility.Name.Must().Be("Cedar Court");
        facility.Address.Must().Be("2 Marina Road");
        facility.Location.VerifyNullable().NotBeNull();
        facility.Location!.X.Must().Be(3.5);
        facility.Location.Y.Must().Be(6.6);
    }

    [Fact]
    public void UpdateDetailsCanClearTheLocation()
    {
        var facility = TestData.Facility(location: new LocationDto { Longitude = 3.4, Latitude = 6.5 });

        facility.UpdateDetails("Palm Court", "1 Marina Road", null);

        facility.Location.VerifyNullable().BeNull();
    }

    [Fact]
    public void ArchiveMarksTheFacilityWithoutRemovingItsPeople()
    {
        var creator = TestData.User();
        var owner = TestData.User("Olu", "Owner", "olu@example.com");
        var facility = TestData.Facility(creator);
        facility.AddOwner(owner);

        facility.Archive();

        facility.IsArchived.Must().BeTrue();
        facility.Managers.Must().Contain(creator);
        facility.Owners.Must().Contain(owner);
    }

    [Fact]
    public void ArchiveThrowsWhenTheFacilityIsAlreadyArchived()
    {
        var facility = TestData.Facility();
        facility.Archive();

        Ensure.Throws<InvalidOperationException>(() => facility.Archive())
            .WithMessage("This facility is already archived");
    }

    [Fact]
    public void RemoveManagerDropsTheManagerAndIgnoresUnknownUsers()
    {
        var creator = TestData.User();
        var facility = TestData.Facility(creator);

        facility.RemoveManager(Guid.NewGuid()).Must().BeFalse();
        facility.RemoveManager(creator.Id).Must().BeTrue();
        facility.Managers.Must().BeEmpty();
    }

    [Fact]
    public void RemoveOwnerKeepsAtLeastOneOwner()
    {
        var first = TestData.User();
        var second = TestData.User("Olu", "Owner", "olu@example.com");
        var facility = TestData.Facility();
        facility.AddOwner(first);
        facility.AddOwner(second);

        facility.RemoveOwner(first.Id).Must().BeTrue();
        facility.Owners.Must().HaveCount(1);
        facility.Owners.Single().Must().Be(second);
        Ensure.Throws<InvalidOperationException>(() => facility.RemoveOwner(second.Id))
            .WithMessage("A facility must have at least one owner");
        facility.Owners.Must().Contain(second);
    }

    [Fact]
    public void RemoveOwnerIgnoresAUserWhoIsNotAnOwner()
    {
        var owner = TestData.User();
        var facility = TestData.Facility();
        facility.AddOwner(owner);

        facility.RemoveOwner(Guid.NewGuid()).Must().BeFalse();
        facility.Owners.Must().Contain(owner);
    }

    [Fact]
    public void DemoteOwnerTurnsTheOwnerIntoAManager()
    {
        var remaining = TestData.User();
        var demoted = TestData.User("Olu", "Owner", "olu@example.com");
        var facility = TestData.Facility();
        facility.AddOwner(remaining);
        facility.AddOwner(demoted);

        facility.DemoteOwner(demoted.Id).Must().BeTrue();

        facility.Owners.Must().HaveCount(1);
        facility.Owners.Single().Must().Be(remaining);
        facility.Managers.Must().Contain(demoted);
    }

    [Fact]
    public void DemoteOwnerKeepsAtLeastOneOwner()
    {
        var owner = TestData.User();
        var facility = TestData.Facility();
        facility.AddOwner(owner);

        Ensure.Throws<InvalidOperationException>(() => facility.DemoteOwner(owner.Id))
            .WithMessage("A facility must have at least one owner");
        facility.Owners.Must().Contain(owner);
        facility.Managers.Must().NotContain(owner);
    }

    [Fact]
    public void ReportIssueFilesTheIssueAgainstTheCurrentTenant()
    {
        var facility = TestData.Facility();
        var tenant = facility.SetTenant(TestData.User());

        var filer = TestData.User();
        var issue = facility.ReportIssue(filer, DateTimeOffset.UtcNow, "Broken window", "Bedroom", null,
            IssuePriority.Low, IssueCategory.Structural);

        facility.Issues.Must().HaveCount(1);
        facility.Issues.Single().Must().Be(issue);
        issue.Facility.Must().Be(facility);
        issue.FiledBy.Must().Be(tenant);
        issue.Filer.Must().Be(filer);
        issue.Priority.Must().Be(IssuePriority.Low);
        issue.Category.Must().Be(IssueCategory.Structural);
    }

    [Fact]
    public void ReportIssueWorksWhenTheFacilityHasNoTenant()
    {
        var manager = TestData.User();
        var facility = TestData.Facility(manager);

        var issue = facility.ReportIssue(manager, DateTimeOffset.UtcNow, "Broken window", "Hall", null,
            IssuePriority.Medium, IssueCategory.Other);

        facility.Issues.Must().HaveCount(1);
        issue.FiledBy.Must().BeNull();
        issue.Filer.Must().Be(manager);
    }
}
