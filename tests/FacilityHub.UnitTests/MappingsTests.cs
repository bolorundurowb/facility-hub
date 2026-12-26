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
    public void Facility_maps_its_location_and_tenant()
    {
        var facility = TestData.Facility(location: new LocationDto { Longitude = 3.4, Latitude = 6.5 });
        facility.SetTenant(null);

        var response = _mapper.Map<FacilityRes>(facility);

        Assert.Equal(facility.Id, response.Id);
        Assert.Equal("Palm Court", response.Name);
        Assert.Equal("1 Marina Road", response.Address);
        Assert.Equal(3.4, response.Location?.Longitude);
        Assert.Equal(6.5, response.Location?.Latitude);
        Assert.Equal("Grace Hopper", response.Tenant?.Name);
        Assert.False(response.IsTenant);
    }

    [Fact]
    public void Facility_without_a_location_or_tenant_maps_to_nulls()
    {
        var facility = TestData.Facility();

        var response = _mapper.Map<FacilityRes>(facility);
        var summary = _mapper.Map<FacilitySummaryDto>(facility);

        Assert.Null(response.Location);
        Assert.Null(response.Tenant);
        Assert.Equal(new FacilitySummaryDto(facility.Id, "Palm Court", "1 Marina Road", null), summary);
    }

    [Fact]
    public void Tenant_without_an_account_uses_the_details_entered_by_the_manager()
    {
        var tenant = TestData.Facility().SetTenant(null);

        var response = _mapper.Map<TenantRes>(tenant);

        Assert.Equal("Grace Hopper", response.Name);
        Assert.Equal("grace@example.com", response.EmailAddress);
        Assert.Equal("0800", response.PhoneNumber);
        Assert.Equal(TestData.TenancyStart, response.StartsAt);
        Assert.Equal(TestData.TenancyEnd, response.EndsAt);
    }

    [Fact]
    public void Tenant_with_an_account_uses_the_account_details_but_keeps_the_phone_number_as_a_fallback()
    {
        var user = TestData.User("Rear Admiral", "Hopper", "admiral@example.com");
        var tenant = TestData.Facility().SetTenant(user);

        var response = _mapper.Map<TenantRes>(tenant);

        Assert.Equal("Rear Admiral Hopper", response.Name);
        Assert.Equal("admiral@example.com", response.EmailAddress);
        Assert.Equal("0800", response.PhoneNumber);
    }

    [Fact]
    public void Tenant_uses_the_most_recently_created_tenancy()
    {
        var tenant = TestData.Facility().SetTenant(null);
        var renewal = new TenancyHistory(new DateOnly(2025, 1, 1), new DateOnly(2025, 12, 31),
            new DateOnly(2024, 12, 1));
        SetCreatedAt(renewal, DateTimeOffset.UtcNow.AddDays(1));
        tenant.History.Insert(0, renewal);

        var response = _mapper.Map<TenantRes>(tenant);

        Assert.Equal(new DateOnly(2025, 1, 1), response.StartsAt);
        Assert.Equal(new DateOnly(2025, 12, 31), response.EndsAt);
    }

    [Fact]
    public void Issue_maps_its_facility_filer_and_repairer()
    {
        var tenantUser = TestData.User("Grace", "Hopper");
        var issue = TestData.Issue(tenantUser);
        var manager = TestData.User();
        issue.Validate(manager, null);
        issue.ScheduleRepair(manager, null, "Bob", "0900");

        var response = _mapper.Map<IssueRes>(issue);

        Assert.Equal(issue.Facility.Id, response.FacilityId);
        Assert.Equal("Palm Court", response.FacilityName);
        Assert.Equal(tenantUser.Id, response.FilerUserId);
        Assert.Equal("Grace Hopper", response.FilerName);
        Assert.Equal(IssueStatus.RepairScheduled, response.Status);
        Assert.Equal(issue.Code, response.Code);
        Assert.Equal("Kitchen", response.Location);
        Assert.Equal("Bob", response.Repairer?.Name);
        Assert.Equal("0900", response.Repairer?.PhoneNumber);
    }

    [Fact]
    public void Issue_filer_name_falls_back_to_the_tenant_name()
    {
        var response = _mapper.Map<IssueRes>(TestData.Issue(tenantUser: null));

        Assert.Null(response.FilerUserId);
        Assert.Equal("Grace Hopper", response.FilerName);
    }

    [Fact]
    public void Document_maps_the_creators_full_name_when_known()
    {
        var withCreator = new Document("lease.pdf", DocumentType.TenancyAgreement, 42, "external-1",
            "https://files.test/1", "application/pdf", TestData.User());
        var withoutCreator = new Document("lease.pdf", DocumentType.TenancyAgreement, 42, "external-1",
            "https://files.test/1", "application/pdf");

        var response = _mapper.Map<DocumentRes>(withCreator);

        Assert.Equal("Ada Lovelace", response.CreatedBy);
        Assert.Equal("lease.pdf", response.FileName);
        Assert.Equal(42, response.FileSize);
        Assert.Equal(DocumentType.TenancyAgreement, response.Type);
        Assert.Null(_mapper.Map<DocumentRes>(withoutCreator).CreatedBy);
    }

    private static void SetCreatedAt(TenancyHistory history, DateTimeOffset createdAt) =>
        typeof(TenancyHistory).GetProperty(nameof(TenancyHistory.CreatedAt))!.SetValue(history, createdAt);
}
