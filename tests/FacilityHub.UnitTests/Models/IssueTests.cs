using FacilityHub.Enums;
using FacilityHub.Models.Data;

namespace FacilityHub.UnitTests.Models;

public class IssueTests
{
    private readonly User _manager = TestData.User();
    private readonly User _tenantUser = TestData.User("Grace", "Hopper", "grace@example.com");

    [Fact]
    public void NewIssueIsFiledWithAShortAlphanumericCodeAndOneLogEntry()
    {
        var issue = TestData.Issue();

        issue.Status.Must().Be(IssueStatus.Filed);
        issue.Priority.Must().Be(IssuePriority.Medium);
        issue.Category.Must().Be(IssueCategory.Plumbing);
        issue.Code.Must().Match("^[a-zA-Z0-9]{8}$");
        issue.Log.Must().HaveCount(1);
        var entry = issue.Log.Single();
        entry.TransitionedFrom.VerifyNullable().BeNull();
        entry.TransitionedTo.Must().Be(IssueStatus.Filed);
    }

    [Theory]
    [InlineData(IssueStatus.Filed, true, true, false, false, false, false)]
    [InlineData(IssueStatus.Validated, false, false, true, false, false, false)]
    [InlineData(IssueStatus.RepairScheduled, false, false, false, true, false, false)]
    [InlineData(IssueStatus.Repaired, false, false, false, false, true, true)]
    [InlineData(IssueStatus.Closed, false, false, false, false, false, false)]
    [InlineData(IssueStatus.Duplicate, false, false, false, false, false, false)]
    public void AllowedTransitionsDependOnTheStatus(IssueStatus status, bool canValidate, bool canMarkAsDuplicate,
        bool canScheduleRepair, bool canMarkAsRepaired, bool canClose, bool canReopen)
    {
        var issue = IssueInStatus(status);

        issue.CanValidate().Must().Be(canValidate);
        issue.CanMarkAsDuplicate().Must().Be(canMarkAsDuplicate);
        issue.CanScheduleRepair().Must().Be(canScheduleRepair);
        issue.CanMarkAsRepaired().Must().Be(canMarkAsRepaired);
        issue.CanClose(_tenantUser).Must().Be(canClose);
        issue.CanReopen(_tenantUser).Must().Be(canReopen);
    }

    [Fact]
    public void ChangePriorityUpdatesThePriority()
    {
        var issue = TestData.Issue();

        issue.ChangePriority(IssuePriority.Emergency);

        issue.Priority.Must().Be(IssuePriority.Emergency);
        issue.Category.Must().Be(IssueCategory.Plumbing);
        issue.Status.Must().Be(IssueStatus.Filed);
    }

    [Fact]
    public void ValidateThrowsUnlessTheIssueIsFreshlyFiled()
    {
        var issue = IssueInStatus(IssueStatus.Validated);

        Ensure.Throws<InvalidOperationException>(() => issue.Validate(_manager, null));
    }

    [Fact]
    public void MarkAsDuplicateThrowsUnlessTheIssueIsFreshlyFiled()
    {
        var issue = IssueInStatus(IssueStatus.Validated);

        Ensure.Throws<InvalidOperationException>(() => issue.MarkAsDuplicate(_manager, null));
    }

    [Fact]
    public void OnlyTheTenantWhoFiledTheIssueCanCloseIt()
    {
        var issue = IssueInStatus(IssueStatus.Repaired);

        issue.CanClose(_tenantUser).Must().BeTrue();
        issue.CanClose(_manager).Must().BeFalse();
    }

    [Fact]
    public void TheTenantCanCloseAnIssueAManagerFiledOnTheirBehalf()
    {
        var facility = TestData.Facility(_manager);
        facility.SetTenant(_tenantUser);
        var issue = facility.ReportIssue(_manager, DateTimeOffset.UtcNow.AddHours(-1), "The tap leaks", "Kitchen",
            null, IssuePriority.Medium, IssueCategory.Plumbing);
        issue.Validate(_manager, null);
        issue.ScheduleRepair(_manager, null, null, null!);
        issue.MarkRepaired(_manager, null);

        issue.Filer.Must().Be(_manager);
        issue.FiledBy.VerifyNullable().NotBeNull();
        issue.CanClose(_tenantUser).Must().BeTrue();
        issue.CanClose(_manager).Must().BeFalse();
    }

    [Fact]
    public void AnOwnerOrManagerCanCloseARepairedIssueOnAVacantFacility()
    {
        var owner = TestData.User("Olu", "Owner", "olu@example.com");
        var facility = TestData.Facility(_manager);
        facility.AddOwner(owner);
        var issue = facility.ReportIssue(_manager, DateTimeOffset.UtcNow.AddHours(-1), "The tap leaks", "Kitchen",
            null, IssuePriority.Medium, IssueCategory.Plumbing);
        issue.Validate(_manager, null);
        issue.ScheduleRepair(_manager, null, null, null!);
        issue.MarkRepaired(_manager, null);

        issue.FiledBy.VerifyNullable().BeNull();
        issue.CanClose(_manager).Must().BeTrue();
        issue.CanClose(owner).Must().BeTrue();
        issue.CanClose(_tenantUser).Must().BeFalse();
    }

    [Fact]
    public void NobodyCanCloseAnIssueFiledByATenantWithoutAnAccount()
    {
        var issue = TestData.Issue(tenantUser: null);
        issue.Validate(_manager, null);
        issue.ScheduleRepair(_manager, null, null, null!);
        issue.MarkRepaired(_manager, null);

        issue.CanClose(_tenantUser).Must().BeFalse();
        issue.CanClose(_manager).Must().BeFalse();
    }

    [Fact]
    public void OnlyTheTenantWhoFiledTheIssueCanReopenIt()
    {
        var issue = IssueInStatus(IssueStatus.Repaired);

        issue.CanReopen(_tenantUser).Must().BeTrue();
        issue.CanReopen(_manager).Must().BeFalse();
    }

    [Fact]
    public void NobodyCanReopenAnIssueFiledByATenantWithoutAnAccount()
    {
        var issue = TestData.Issue(tenantUser: null);
        issue.Validate(_manager, null);
        issue.ScheduleRepair(_manager, null, null, null!);
        issue.MarkRepaired(_manager, null);

        issue.CanReopen(_tenantUser).Must().BeFalse();
    }

    [Fact]
    public void ReopenReturnsTheIssueToFiledAndRecordsTheReason()
    {
        var issue = IssueInStatus(IssueStatus.Repaired);

        issue.Reopen(_tenantUser, "The tap still leaks");

        issue.Status.Must().Be(IssueStatus.Filed);
        issue.CanValidate().Must().BeTrue();
        issue.CanMarkAsDuplicate().Must().BeTrue();
        issue.Log[^1].TransitionedFrom.Must().Be(IssueStatus.Repaired);
        issue.Log[^1].TransitionedTo.Must().Be(IssueStatus.Filed);
        issue.Log[^1].Notes.Must().Be("Transitioned By: Grace Hopper\nThe tap still leaks");
    }

    [Fact]
    public void AReopenedIssueCanBeValidatedAndScheduledAgain()
    {
        var issue = IssueInStatus(IssueStatus.Repaired);
        issue.Reopen(_tenantUser, "The tap still leaks");

        issue.Validate(_manager, "Seen again");
        issue.ScheduleRepair(_manager, "Plumber booked", "Bob", "0900");

        issue.Status.Must().Be(IssueStatus.RepairScheduled);
        issue.Log.Select(x => (x.TransitionedFrom, x.TransitionedTo)).Must().BeSequenceEqual(
        [
            (null, IssueStatus.Filed),
            (IssueStatus.Filed, IssueStatus.Validated),
            (IssueStatus.Validated, IssueStatus.RepairScheduled),
            (IssueStatus.RepairScheduled, IssueStatus.Repaired),
            (IssueStatus.Repaired, IssueStatus.Filed),
            (IssueStatus.Filed, IssueStatus.Validated),
            (IssueStatus.Validated, IssueStatus.RepairScheduled)
        ]);
    }

    [Fact]
    public void ScheduleRepairRecordsTheRepairer()
    {
        var issue = TestData.Issue();
        issue.Validate(_manager, null);

        issue.ScheduleRepair(_manager, null, "Bob", "0900");

        issue.Status.Must().Be(IssueStatus.RepairScheduled);
        issue.Repairer.VerifyNullable().NotBeNull();
        issue.Repairer!.Name.Must().Be("Bob");
        issue.Repairer.PhoneNumber.Must().Be("0900");
        issue.ScheduledRepairDate.VerifyNullable().BeNull();
        issue.ScheduledRepairStartTime.VerifyNullable().BeNull();
        issue.ScheduledRepairEndTime.VerifyNullable().BeNull();
    }

    [Fact]
    public void ScheduleRepairRecordsTheWindow()
    {
        var issue = TestData.Issue();
        issue.Validate(_manager, null);
        var date = new DateOnly(2026, 12, 28);
        var start = new TimeOnly(9, 0);
        var end = new TimeOnly(12, 0);

        issue.ScheduleRepair(_manager, null, "Bob", "0900", date, start, end);

        issue.ScheduledRepairDate.Must().Be(date);
        issue.ScheduledRepairStartTime.Must().Be(start);
        issue.ScheduledRepairEndTime.Must().Be(end);
    }

    [Theory]
    [InlineData(IssueStatus.Filed)]
    [InlineData(IssueStatus.RepairScheduled)]
    [InlineData(IssueStatus.Repaired)]
    [InlineData(IssueStatus.Closed)]
    [InlineData(IssueStatus.Duplicate)]
    public void ScheduleRepairThrowsUnlessTheIssueIsValidated(IssueStatus status)
    {
        var issue = IssueInStatus(status);

        Ensure.Throws<InvalidOperationException>(() => issue.ScheduleRepair(_manager, null, "Bob", "0900"));
        issue.Status.Must().Be(status);
    }

    [Fact]
    public void EveryTransitionIsLoggedInOrderWithItsNotes()
    {
        var issue = TestData.Issue(_tenantUser);

        issue.Validate(_manager, "Confirmed on site");
        issue.ScheduleRepair(_manager, "Plumber booked", "Bob", "0900");
        issue.MarkRepaired(_manager, "New washer fitted");
        issue.Close(_tenantUser);

        issue.Log.Select(x => (x.TransitionedFrom, x.TransitionedTo)).Must().BeSequenceEqual(
        [
            (null, IssueStatus.Filed),
            (IssueStatus.Filed, IssueStatus.Validated),
            (IssueStatus.Validated, IssueStatus.RepairScheduled),
            (IssueStatus.RepairScheduled, IssueStatus.Repaired),
            (IssueStatus.Repaired, IssueStatus.Closed)
        ]);
        issue.Log[1].Notes.Must().EndWith("\nConfirmed on site");
    }

    [Fact]
    public void LogNotesContainTheManagersName()
    {
        var issue = TestData.Issue();

        issue.Validate(_manager, "Confirmed");

        issue.Log[^1].Notes.Must().Be("Transitioned By: Ada Lovelace\nConfirmed");
    }

    [Fact]
    public void AddingACommentDoesNotChangeTheStatusOrTheLog()
    {
        var issue = TestData.Issue(_tenantUser);
        var status = issue.Status;
        var logCount = issue.Log.Count;

        var comment = issue.AddComment(_tenantUser, "  The leak is worse at night.  ");

        comment.Body.Must().Be("The leak is worse at night.");
        comment.Author.Must().Be(_tenantUser);
        comment.Issue.Must().Be(issue);
        comment.CreatedAt.Must().BeWithin(TimeSpan.FromMinutes(1), DateTimeOffset.UtcNow);
        issue.Comments.Must().HaveCount(1);
        issue.Comments.Single().Must().Be(comment);
        issue.Status.Must().Be(status);
        issue.Log.Must().HaveCount(logCount);
    }

    private Issue IssueInStatus(IssueStatus status)
    {
        var issue = TestData.Issue(_tenantUser);

        switch (status)
        {
            case IssueStatus.Filed:
                break;
            case IssueStatus.Validated:
                issue.Validate(_manager, null);
                break;
            case IssueStatus.Duplicate:
                issue.MarkAsDuplicate(_manager, null);
                break;
            case IssueStatus.RepairScheduled:
                issue.Validate(_manager, null);
                issue.ScheduleRepair(_manager, null, null, null!);
                break;
            case IssueStatus.Repaired:
                issue.Validate(_manager, null);
                issue.ScheduleRepair(_manager, null, null, null!);
                issue.MarkRepaired(_manager, null);
                break;
            case IssueStatus.Closed:
                issue.Validate(_manager, null);
                issue.ScheduleRepair(_manager, null, null, null!);
                issue.MarkRepaired(_manager, null);
                issue.Close(_tenantUser);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(status));
        }

        issue.Status.Must().Be(status);
        return issue;
    }
}
