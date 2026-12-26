using FacilityHub.Enums;
using FacilityHub.Models.Data;

namespace FacilityHub.UnitTests.Models;

public class IssueTests
{
    private readonly User _manager = TestData.User();
    private readonly User _tenantUser = TestData.User("Grace", "Hopper", "grace@example.com");

    [Fact]
    public void New_issue_is_filed_with_a_short_alphanumeric_code_and_one_log_entry()
    {
        var issue = TestData.Issue();

        Assert.Equal(IssueStatus.Filed, issue.Status);
        Assert.Matches("^[a-zA-Z0-9]{8}$", issue.Code);
        var entry = Assert.Single(issue.Log);
        Assert.Null(entry.TransitionedFrom);
        Assert.Equal(IssueStatus.Filed, entry.TransitionedTo);
    }

    [Theory]
    [InlineData(IssueStatus.Filed, true, true, false, false, false)]
    [InlineData(IssueStatus.Validated, false, false, true, false, false)]
    [InlineData(IssueStatus.RepairScheduled, false, false, false, true, false)]
    [InlineData(IssueStatus.Repaired, false, false, false, false, true)]
    [InlineData(IssueStatus.Closed, false, false, false, false, false)]
    [InlineData(IssueStatus.Duplicate, false, false, false, false, false)]
    public void Allowed_transitions_depend_on_the_status(IssueStatus status, bool canValidate, bool canMarkAsDuplicate,
        bool canScheduleRepair, bool canMarkAsRepaired, bool canClose)
    {
        var issue = IssueInStatus(status);

        Assert.Equal(canValidate, issue.CanValidate());
        Assert.Equal(canMarkAsDuplicate, issue.CanMarkAsDuplicate());
        Assert.Equal(canScheduleRepair, issue.CanScheduleRepair());
        Assert.Equal(canMarkAsRepaired, issue.CanMarkAsRepaired());
        Assert.Equal(canClose, issue.CanClose(_tenantUser));
    }

    [Fact]
    public void Validate_throws_unless_the_issue_is_freshly_filed()
    {
        var issue = IssueInStatus(IssueStatus.Validated);

        Assert.Throws<InvalidOperationException>(() => issue.Validate(_manager, null));
    }

    [Fact]
    public void MarkAsDuplicate_throws_unless_the_issue_is_freshly_filed()
    {
        var issue = IssueInStatus(IssueStatus.Validated);

        Assert.Throws<InvalidOperationException>(() => issue.MarkAsDuplicate(_manager, null));
    }

    [Fact]
    public void Only_the_tenant_who_filed_the_issue_can_close_it()
    {
        var issue = IssueInStatus(IssueStatus.Repaired);

        Assert.True(issue.CanClose(_tenantUser));
        Assert.False(issue.CanClose(_manager));
    }

    [Fact]
    public void Nobody_can_close_an_issue_filed_by_a_tenant_without_an_account()
    {
        var issue = TestData.Issue(tenantUser: null);
        issue.Validate(_manager, null);
        issue.ScheduleRepair(_manager, null, null, null!);
        issue.MarkRepaired(_manager, null);

        Assert.False(issue.CanClose(_tenantUser));
    }

    [Fact]
    public void ScheduleRepair_records_the_repairer()
    {
        var issue = TestData.Issue();
        issue.Validate(_manager, null);

        issue.ScheduleRepair(_manager, null, "Bob", "0900");

        Assert.Equal(IssueStatus.RepairScheduled, issue.Status);
        Assert.Equal("Bob", issue.Repairer?.Name);
        Assert.Equal("0900", issue.Repairer?.PhoneNumber);
    }

    [Theory]
    [InlineData(IssueStatus.Filed)]
    [InlineData(IssueStatus.RepairScheduled)]
    [InlineData(IssueStatus.Repaired)]
    [InlineData(IssueStatus.Closed)]
    [InlineData(IssueStatus.Duplicate)]
    public void ScheduleRepair_throws_unless_the_issue_is_validated(IssueStatus status)
    {
        var issue = IssueInStatus(status);

        Assert.Throws<InvalidOperationException>(() => issue.ScheduleRepair(_manager, null, "Bob", "0900"));
        Assert.Equal(status, issue.Status);
    }

    [Fact]
    public void Every_transition_is_logged_in_order_with_its_notes()
    {
        var issue = TestData.Issue(_tenantUser);

        issue.Validate(_manager, "Confirmed on site");
        issue.ScheduleRepair(_manager, "Plumber booked", "Bob", "0900");
        issue.MarkRepaired(_manager, "New washer fitted");
        issue.Close(_tenantUser);

        Assert.Equal(
            new (IssueStatus?, IssueStatus)[]
            {
                (null, IssueStatus.Filed),
                (IssueStatus.Filed, IssueStatus.Validated),
                (IssueStatus.Validated, IssueStatus.RepairScheduled),
                (IssueStatus.RepairScheduled, IssueStatus.Repaired),
                (IssueStatus.Repaired, IssueStatus.Closed)
            },
            issue.Log.Select(x => (x.TransitionedFrom, x.TransitionedTo)));
        Assert.EndsWith("\nConfirmed on site", issue.Log[1].Notes);
    }

    [Fact]
    public void Known_defect_log_notes_contain_a_type_name_instead_of_the_managers_name()
    {
        var issue = TestData.Issue();

        issue.Validate(_manager, "Confirmed");

        // Issue formats the FullName method itself instead of calling it.
        Assert.Equal("Transitioned By: System.Func`1[System.String]\nConfirmed", issue.Log[^1].Notes);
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

        Assert.Equal(status, issue.Status);
        return issue;
    }
}
