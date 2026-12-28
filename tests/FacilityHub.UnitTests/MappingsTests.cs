using FacilityHub.Enums;
using FacilityHub.Models.Data;
using FacilityHub.Models.DTOs;
using FacilityHub.Models.Response;
using Mapster;
using MapsterMapper;

namespace FacilityHub.UnitTests;

public class MappingsTests
{
    private readonly Mapper _mapper;

    public MappingsTests()
    {
        var config = new TypeAdapterConfig();
        new Mappings().Register(config);
        _mapper = new Mapper(config);
    }

    [Fact]
    public void FacilityMapsItsLocationAndTenant()
    {
        var facility = TestData.Facility(location: new LocationDto { Longitude = 3.4, Latitude = 6.5 });
        facility.SetTenant(null);

        var response = _mapper.Map<FacilityRes>(facility);

        response.Id.Must().Be(facility.Id);
        response.Name.Must().Be("Palm Court");
        response.Address.Must().Be("1 Marina Road");
        response.Location.VerifyNullable().NotBeNull();
        response.Location!.Longitude.Must().Be(3.4);
        response.Location.Latitude.Must().Be(6.5);
        response.Tenant.VerifyNullable().NotBeNull();
        response.Tenant!.Name.Must().Be("Grace Hopper");
        response.IsTenant.Must().BeFalse();
        response.IsArchived.Must().BeFalse();
        response.Managers.Must().HaveCount(1);
        response.Managers.Single().EmailAddress.Must().Be(facility.Managers.Single().EmailAddress);
        response.Owners.Must().BeEmpty();
    }

    [Fact]
    public void FacilityWithoutALocationOrTenantMapsToNulls()
    {
        var facility = TestData.Facility();

        var response = _mapper.Map<FacilityRes>(facility);
        var summary = _mapper.Map<FacilitySummaryDto>(facility);

        response.Location.VerifyNullable().BeNull();
        response.Tenant.VerifyNullable().BeNull();
        summary.Must().Be(new FacilitySummaryDto(facility.Id, "Palm Court", "1 Marina Road", null));
    }

    [Fact]
    public void TenantWithoutAnAccountUsesTheDetailsEnteredByTheManager()
    {
        var tenant = TestData.Facility().SetTenant(null);

        var response = _mapper.Map<TenantRes>(tenant);

        response.Name.Must().Be("Grace Hopper");
        response.EmailAddress.Must().Be("grace@example.com");
        response.PhoneNumber.Must().Be("0800");
        response.StartsAt.Must().Be(TestData.TenancyStart);
        response.EndsAt.Must().Be(TestData.TenancyEnd);
    }

    [Fact]
    public void TenantWithAnAccountUsesTheAccountDetailsButKeepsThePhoneNumberAsAFallback()
    {
        var user = TestData.User("Rear Admiral", "Hopper", "admiral@example.com");
        var tenant = TestData.Facility().SetTenant(user);

        var response = _mapper.Map<TenantRes>(tenant);

        response.Name.Must().Be("Rear Admiral Hopper");
        response.EmailAddress.Must().Be("admiral@example.com");
        response.PhoneNumber.Must().Be("0800");
    }

    [Fact]
    public void TenantUsesTheMostRecentlyCreatedTenancy()
    {
        var tenant = TestData.Facility().SetTenant(null);
        var renewal = new TenancyHistory(new DateOnly(2025, 1, 1), new DateOnly(2025, 12, 31),
            new DateOnly(2024, 12, 1));
        SetCreatedAt(renewal, DateTimeOffset.UtcNow.AddDays(1));
        tenant.History.Insert(0, renewal);

        var response = _mapper.Map<TenantRes>(tenant);

        response.StartsAt.Must().Be(new DateOnly(2025, 1, 1));
        response.EndsAt.Must().Be(new DateOnly(2025, 12, 31));
    }

    [Fact]
    public void IssueMapsItsFacilityFilerAndRepairer()
    {
        var tenantUser = TestData.User("Grace", "Hopper");
        var issue = TestData.Issue(tenantUser);
        var manager = TestData.User();
        issue.Validate(manager, null);
        var date = new DateOnly(2026, 12, 28);
        var start = new TimeOnly(9, 0);
        var end = new TimeOnly(12, 0);
        issue.ScheduleRepair(manager, null, "Bob", "0900", date, start, end);

        var response = _mapper.Map<IssueRes>(issue);

        response.FacilityId.VerifyNullable().NotBeNull();
        response.FacilityId!.Value.Must().Be(issue.Facility.Id);
        response.FacilityName.Must().Be("Palm Court");
        response.FilerUserId.VerifyNullable().NotBeNull();
        response.FilerUserId!.Value.Must().Be(tenantUser.Id);
        response.FilerName.Must().Be("Grace Hopper");
        response.FilerTenantId.VerifyNullable().NotBeNull();
        response.Status.Must().Be(IssueStatus.RepairScheduled);
        response.Priority.Must().Be(IssuePriority.Medium);
        response.Category.Must().Be(IssueCategory.Plumbing);
        response.Code.Must().Be(issue.Code);
        response.Location.Must().Be("Kitchen");
        response.Repairer.VerifyNullable().NotBeNull();
        response.Repairer!.Name.Must().Be("Bob");
        response.Repairer.PhoneNumber.Must().Be("0900");
        response.ScheduledRepairDate.Must().Be(date);
        response.ScheduledRepairStartTime.Must().Be(start);
        response.ScheduledRepairEndTime.Must().Be(end);
    }

    [Fact]
    public void IssueMapsTheManagerWhoFiledIt()
    {
        var manager = TestData.User();
        var issue = TestData.Issue(TestData.User("Grace", "Hopper"), manager);

        var response = _mapper.Map<IssueRes>(issue);

        response.FilerUserId.VerifyNullable().NotBeNull();
        response.FilerUserId!.Value.Must().Be(manager.Id);
        response.FilerName.Must().Be("Ada Lovelace");
        response.FilerTenantId.VerifyNullable().NotBeNull();
    }

    [Fact]
    public void IssueFiledOnAVacantFacilityHasNoTenantFiler()
    {
        var manager = TestData.User();
        var facility = TestData.Facility(manager);
        var issue = facility.ReportIssue(manager, DateTimeOffset.UtcNow, "Broken window", "Hall", null,
            IssuePriority.Medium, IssueCategory.Other);

        var response = _mapper.Map<IssueRes>(issue);

        response.FilerUserId.VerifyNullable().NotBeNull();
        response.FilerUserId!.Value.Must().Be(manager.Id);
        response.FilerName.Must().Be("Ada Lovelace");
        response.FilerTenantId.VerifyNullable().BeNull();
    }

    [Fact]
    public void CommentMapsTheAuthorsFullName()
    {
        var author = TestData.User("Grace", "Hopper");
        var issue = TestData.Issue(author);
        var comment = issue.AddComment(author, "Please call before visiting.");

        var response = _mapper.Map<IssueCommentRes>(comment);

        response.Id.Must().Be(comment.Id);
        response.Body.Must().Be("Please call before visiting.");
        response.AuthorName.Must().Be("Grace Hopper");
        response.CreatedAt.Must().Be(comment.CreatedAt);
    }

    [Fact]
    public void DocumentMapsTheCreatorsFullNameWhenKnown()
    {
        var withCreator = new Document("lease.pdf", DocumentType.TenancyAgreement, 42, "external-1",
            "https://files.test/1", "application/pdf", TestData.User());
        var withoutCreator = new Document("lease.pdf", DocumentType.TenancyAgreement, 42, "external-1",
            "https://files.test/1", "application/pdf");

        var response = _mapper.Map<DocumentRes>(withCreator);

        response.CreatedBy.Must().Be("Ada Lovelace");
        response.FileName.Must().Be("lease.pdf");
        response.FileSize.Must().Be(42);
        response.Type.Must().Be(DocumentType.TenancyAgreement);
        _mapper.Map<DocumentRes>(withoutCreator).CreatedBy.Must().BeNull();
    }

    private static void SetCreatedAt(TenancyHistory history, DateTimeOffset createdAt) =>
        typeof(TenancyHistory).GetProperty(nameof(TenancyHistory.CreatedAt))!.SetValue(history, createdAt);
}
