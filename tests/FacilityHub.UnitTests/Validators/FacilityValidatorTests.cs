using FacilityHub.Models.DTOs;
using FacilityHub.Models.Request;
using FacilityHub.Validators;
using FluentValidation.TestHelper;

namespace FacilityHub.UnitTests.Validators;

public class FacilityValidatorTests
{
    private static readonly DateOnly Today = DateOnly.FromDateTime(DateTime.UtcNow);

    [Fact]
    public void CreateFacilityAcceptsARequestWithoutALocation() =>
        new CreateFacilityReqValidator()
            .TestValidate(new CreateFacilityReq { Name = "Palm Court", Address = "1 Marina Road" })
            .ShouldNotHaveAnyValidationErrors();

    [Fact]
    public void CreateFacilityRequiresANameAndAnAddress()
    {
        var result = new CreateFacilityReqValidator().TestValidate(new CreateFacilityReq { Name = " ", Address = "" });

        result.ShouldHaveValidationErrorFor(x => x.Name).WithErrorMessage("Name cannot be empty");
        result.ShouldHaveValidationErrorFor(x => x.Address).WithErrorMessage("Address cannot be empty");
    }

    [Fact]
    public void CreateFacilityValidatesTheLocationWhenThereIsOne() =>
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
    public void LocationMustBeWithinTheCoordinateRange(double longitude, double latitude, bool longitudeValid,
        bool latitudeValid)
    {
        var result = new LocationDtoValidator()
            .TestValidate(new LocationDto { Longitude = longitude, Latitude = latitude });

        result.Errors.All(x => x.PropertyName != nameof(LocationDto.Longitude)).Must().Be(longitudeValid);
        result.Errors.All(x => x.PropertyName != nameof(LocationDto.Latitude)).Must().Be(latitudeValid);
    }

    [Fact]
    public void UpdateFacilityRequiresANameAndAnAddress()
    {
        var result = new UpdateFacilityReqValidator().TestValidate(new UpdateFacilityReq { Name = " ", Address = "" });

        result.ShouldHaveValidationErrorFor(x => x.Name).WithErrorMessage("Name cannot be empty");
        result.ShouldHaveValidationErrorFor(x => x.Address).WithErrorMessage("Address cannot be empty");
    }

    [Fact]
    public void UpdateFacilityValidatesTheLocationWhenThereIsOne() =>
        new UpdateFacilityReqValidator()
            .TestValidate(new UpdateFacilityReq
            {
                Name = "Palm Court",
                Address = "1 Marina Road",
                Location = new LocationDto { Longitude = 0, Latitude = 91 }
            })
            .ShouldHaveValidationErrorFor("Location.Latitude")
            .Only();

    [Fact]
    public void InvitationRequiresAFacilityAndAnEmailAddress()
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
    public void FacilityListAcceptsTheDefaultPagingValues() =>
        new FacilityListReqValidator().TestValidate(new FacilityListReq()).ShouldNotHaveAnyValidationErrors();

    [Theory]
    [InlineData(0, 10)]
    [InlineData(1, 0)]
    [InlineData(1, 101)]
    public void FacilityListRejectsPagingOutsideTheAllowedRange(int page, int pageSize)
    {
        var result = new FacilityListReqValidator()
            .TestValidate(new FacilityListReq { Page = page, PageSize = pageSize });

        result.Errors.Must().NotBeEmpty();
    }

    [Fact]
    public void FacilityListRejectsAnUnknownRole()
    {
        new FacilityListReqValidator()
            .TestValidate(new FacilityListReq { Role = (FacilityHub.Enums.FacilityRole)99 })
            .ShouldHaveValidationErrorFor(x => x.Role)
            .WithErrorMessage("Role must be rented, owned or managed");
    }

    [Fact]
    public void HandlingAnInvitationRequiresAClaimToken()
    {
        var validator = new InvitationHandlingReqValidator();

        validator.TestValidate(new InvitationHandlingReq())
            .ShouldHaveValidationErrorFor(x => x.ClaimToken)
            .WithErrorMessage("A claim token is required");
        validator.TestValidate(new InvitationHandlingReq { ClaimToken = Guid.NewGuid() })
            .ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void SetTenantAcceptsACompleteRequestWithoutAPhoneNumber() =>
        new SetFacilityTenantReqValidator().TestValidate(TenantRequest()).ShouldNotHaveAnyValidationErrors();

    [Fact]
    public void SetTenantRequiresEveryMandatoryField()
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
    public void SetTenantRequiresTheEndDateToBeAfterTheStartDate(int lengthInDays)
    {
        var request = TenantRequest();
        request.EndsAt = request.StartsAt.AddDays(lengthInDays);

        new SetFacilityTenantReqValidator().TestValidate(request)
            .ShouldHaveValidationErrorFor(x => x.EndsAt)
            .WithErrorMessage("The end date cannot be before the start date")
            .Only();
    }

    [Fact]
    public void SetTenantRejectsAPaymentDateInTheFuture()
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
