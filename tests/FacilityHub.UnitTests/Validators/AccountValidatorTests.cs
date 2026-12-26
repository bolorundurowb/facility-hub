using FacilityHub.Models.Request;
using FacilityHub.Validators;
using FluentValidation.TestHelper;

namespace FacilityHub.UnitTests.Validators;

public class AccountValidatorTests
{
    public static TheoryData<string?> InvalidEmailAddresses => new() { (string?)null, "", "   ", "not-an-email" };

    [Fact]
    public void LoginAcceptsAnEmailAddressAndPassword() =>
        new LoginReqValidator()
            .TestValidate(new LoginReq { EmailAddress = "ada@example.com", Password = "x" })
            .ShouldNotHaveAnyValidationErrors();

    [Theory]
    [MemberData(nameof(InvalidEmailAddresses))]
    public void LoginRejectsAnInvalidEmailAddress(string? emailAddress) =>
        new LoginReqValidator()
            .TestValidate(new LoginReq { EmailAddress = emailAddress!, Password = "x" })
            .ShouldHaveValidationErrorFor(x => x.EmailAddress);

    [Fact]
    public void LoginRequiresAPassword() =>
        new LoginReqValidator()
            .TestValidate(new LoginReq { EmailAddress = "ada@example.com", Password = "" })
            .ShouldHaveValidationErrorFor(x => x.Password)
            .Only();

    [Fact]
    public void RegisterAcceptsAOneCharacterPasswordAndNoNames() =>
        new RegisterReqValidator()
            .TestValidate(new RegisterReq { EmailAddress = "ada@example.com", Password = "x" })
            .ShouldNotHaveAnyValidationErrors();

    [Theory]
    [MemberData(nameof(InvalidEmailAddresses))]
    public void RegisterRejectsAnInvalidEmailAddress(string? emailAddress) =>
        new RegisterReqValidator()
            .TestValidate(new RegisterReq { EmailAddress = emailAddress!, Password = "x" })
            .ShouldHaveValidationErrorFor(x => x.EmailAddress);

    [Fact]
    public void RegisterRequiresAPassword() =>
        new RegisterReqValidator()
            .TestValidate(new RegisterReq { EmailAddress = "ada@example.com" })
            .ShouldHaveValidationErrorFor(x => x.Password)
            .Only();

    [Fact]
    public void ForgotPasswordAcceptsAnEmailAddress() =>
        new ForgotPasswordReqValidator()
            .TestValidate(new ForgotPasswordReq { EmailAddress = "ada@example.com" })
            .ShouldNotHaveAnyValidationErrors();

    [Theory]
    [InlineData("", "An email address is required")]
    [InlineData("not-an-email", "Invalid email address")]
    public void ForgotPasswordExplainsAnInvalidEmailAddress(string emailAddress, string message) =>
        new ForgotPasswordReqValidator()
            .TestValidate(new ForgotPasswordReq { EmailAddress = emailAddress })
            .ShouldHaveValidationErrorFor(x => x.EmailAddress)
            .WithErrorMessage(message);

    [Fact]
    public void PasswordResetAcceptsACompleteRequest() =>
        new PasswordResetReqValidator()
            .TestValidate(new PasswordResetReq { UserId = Guid.NewGuid(), ResetCode = "ABC", Password = "x" })
            .ShouldNotHaveAnyValidationErrors();

    [Fact]
    public void PasswordResetRequiresEveryField()
    {
        var result = new PasswordResetReqValidator().TestValidate(new PasswordResetReq());

        result.ShouldHaveValidationErrorFor(x => x.UserId).WithErrorMessage("Invalid user id");
        result.ShouldHaveValidationErrorFor(x => x.ResetCode);
        result.ShouldHaveValidationErrorFor(x => x.Password);
    }

    [Fact]
    public void UpdatePasswordRequiresBothPasswords()
    {
        var validator = new UpdatePasswordReqValidator();

        var result = validator.TestValidate(new UpdatePasswordReq());

        result.ShouldHaveValidationErrorFor(x => x.CurrentPassword);
        result.ShouldHaveValidationErrorFor(x => x.Password);
        validator.TestValidate(new UpdatePasswordReq { CurrentPassword = "x", Password = "y" })
            .ShouldNotHaveAnyValidationErrors();
    }
}
