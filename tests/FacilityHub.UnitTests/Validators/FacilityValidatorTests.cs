using FacilityHub.Models.DTOs;
using FacilityHub.Models.Request;
using FacilityHub.Models.Validators;
using FluentValidation.TestHelper;

namespace FacilityHub.UnitTests.Validators;

public class FacilityValidatorTests
{
    private static readonly DateOnly Today = DateOnly.FromDateTime(DateTime.UtcNow);

    [Fact]
    public void Create_facility_accepts_a_request_without_a_location() =>
        new CreateFacilityReqValidator()
            .TestValidate(new CreateFacilityReq { Name = "Palm Court", Address = "1 Marina Road" })
            .ShouldNotHaveAnyValidationErrors();

    [Fact]
    public void Create_facility_requires_a_name_and_an_address()
    {
        var result = new CreateFacilityReqValidator().TestValidate(new CreateFacilityReq { Name = " ", Address = "" });

        result.ShouldHaveValidationErrorFor(x => x.Name).WithErrorMessage("Name cannot be empty");
        result.ShouldHaveValidationErrorFor(x => x.Address).WithErrorMessage("Address cannot be empty");
    }

    [Fact]
    public void Create_facility_validates_the_location_when_there_is_one() =>
        new CreateFacilityReqValidator()
            .TestValidate(new CreateFacilityReq
            {
                Name = "Palm Court",
                Address = "1 Marina Road",
                Location = new LocationDto { Longitude = 181, Latitude = 0 }
            })
            .ShouldHaveValidationErrorFor("Location.Longitude")
            .Only();

    [Theory]
    [InlineData(-180, -90, true, true)]
    [InlineData(180, 90, true, true)]
    [InlineData(-180.1, 0, false, true)]
    [InlineData(180.1, 0, false, true)]
    [InlineData(0, -90.1, true, false)]
    [InlineData(0, 90.1, true, false)]
    public void Location_must_be_within_the_coordinate_range(double longitude, double latitude, bool longitudeValid,
        bool latitudeValid)
    {
        var result = new LocationDtoValidator()
            .TestValidate(new LocationDto { Longitude = longitude, Latitude = latitude });

        Assert.Equal(longitudeValid, result.Errors.All(x => x.PropertyName != nameof(LocationDto.Longitude)));
        Assert.Equal(latitudeValid, result.Errors.All(x => x.PropertyName != nameof(LocationDto.Latitude)));
    }

    [Fact]
    public void Invitation_requires_a_facility_and_an_email_address()
    {
        var validator = new FacilityInvitationReqValidator();

        var result = validator.TestValidate(new FacilityInvitationReq { EmailAddress = "nope" });

        result.ShouldHaveValidationErrorFor(x => x.FacilityId).WithErrorMessage("A facility ID is required");
        result.ShouldHaveValidationErrorFor(x => x.EmailAddress).WithErrorMessage("Invalid email address");
        validator.TestValidate(new FacilityInvitationReq
                { FacilityId = Guid.NewGuid(), EmailAddress = "grace@example.com" })
            .ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void Handling_an_invitation_requires_a_claim_token()
    {
        var validator = new InvitationHandlingReqValidator();

        validator.TestValidate(new InvitationHandlingReq())
            .ShouldHaveValidationErrorFor(x => x.ClaimToken)
            .WithErrorMessage("A claim token is required");
        validator.TestValidate(new InvitationHandlingReq { ClaimToken = Guid.NewGuid() })
            .ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void Set_tenant_accepts_a_complete_request_without_a_phone_number() =>
        new SetFacilityTenantReqValidator().TestValidate(TenantRequest()).ShouldNotHaveAnyValidationErrors();

    [Fact]
    public void Set_tenant_requires_every_mandatory_field()
    {
        var result = new SetFacilityTenantReqValidator().TestValidate(new SetFacilityTenantReq());

        result.ShouldHaveValidationErrorFor(x => x.FacilityId);
        result.ShouldHaveValidationErrorFor(x => x.Name);
        result.ShouldHaveValidationErrorFor(x => x.EmailAddress);
        result.ShouldHaveValidationErrorFor(x => x.StartsAt);
        result.ShouldHaveValidationErrorFor(x => x.EndsAt);
        result.ShouldHaveValidationErrorFor(x => x.PaidAt);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Set_tenant_requires_the_end_date_to_be_after_the_start_date(int lengthInDays)
    {
        var request = TenantRequest();
        request.EndsAt = request.StartsAt.AddDays(lengthInDays);

        new SetFacilityTenantReqValidator().TestValidate(request)
            .ShouldHaveValidationErrorFor(x => x.EndsAt)
            .WithErrorMessage("The end date cannot be before the start date")
            .Only();
    }

    [Fact]
    public void Set_tenant_rejects_a_payment_date_in_the_future()
    {
        var request = TenantRequest();
        request.PaidAt = Today.AddDays(2);

        new SetFacilityTenantReqValidator().TestValidate(request)
            .ShouldHaveValidationErrorFor(x => x.PaidAt)
            .WithErrorMessage("The payment time cannot be in the future")
            .Only();
    }

    private static SetFacilityTenantReq TenantRequest() => new()
    {
        FacilityId = Guid.NewGuid(),
        Name = "Grace Hopper",
        EmailAddress = "grace@example.com",
        StartsAt = Today,
        EndsAt = Today.AddYears(1),
        PaidAt = Today.AddDays(-1)
    };
}
