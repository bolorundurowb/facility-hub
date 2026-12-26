using FacilityHub.Models.Request;
using FacilityHub.Models.Validators;
using FluentValidation.TestHelper;

namespace FacilityHub.UnitTests.Validators;

public class AccountValidatorTests
{
    public static TheoryData<string?> InvalidEmailAddresses => new() { (string?)null, "", "   ", "not-an-email" };

    [Fact]
    public void Login_accepts_an_email_address_and_password() =>
        new LoginReqValidator()
            .TestValidate(new LoginReq { EmailAddress = "ada@example.com", Password = "x" })
            .ShouldNotHaveAnyValidationErrors();

    [Theory]
    [MemberData(nameof(InvalidEmailAddresses))]
    public void Login_rejects_an_invalid_email_address(string? emailAddress) =>
        new LoginReqValidator()
            .TestValidate(new LoginReq { EmailAddress = emailAddress!, Password = "x" })
            .ShouldHaveValidationErrorFor(x => x.EmailAddress);

    [Fact]
    public void Login_requires_a_password() =>
        new LoginReqValidator()
            .TestValidate(new LoginReq { EmailAddress = "ada@example.com", Password = "" })
            .ShouldHaveValidationErrorFor(x => x.Password)
            .Only();

    [Fact]
    public void Register_accepts_a_one_character_password_and_no_names() =>
        new RegisterReqValidator()
            .TestValidate(new RegisterReq { EmailAddress = "ada@example.com", Password = "x" })
            .ShouldNotHaveAnyValidationErrors();

    [Theory]
    [MemberData(nameof(InvalidEmailAddresses))]
    public void Register_rejects_an_invalid_email_address(string? emailAddress) =>
        new RegisterReqValidator()
            .TestValidate(new RegisterReq { EmailAddress = emailAddress!, Password = "x" })
            .ShouldHaveValidationErrorFor(x => x.EmailAddress);

    [Fact]
    public void Register_requires_a_password() =>
        new RegisterReqValidator()
            .TestValidate(new RegisterReq { EmailAddress = "ada@example.com" })
            .ShouldHaveValidationErrorFor(x => x.Password)
            .Only();

    [Fact]
    public void Forgot_password_accepts_an_email_address() =>
        new ForgotPasswordReqValidator()
            .TestValidate(new ForgotPasswordReq { EmailAddress = "ada@example.com" })
            .ShouldNotHaveAnyValidationErrors();

    [Theory]
    [InlineData("", "An email address is required")]
    [InlineData("not-an-email", "Invalid email address")]
    public void Forgot_password_explains_an_invalid_email_address(string emailAddress, string message) =>
        new ForgotPasswordReqValidator()
            .TestValidate(new ForgotPasswordReq { EmailAddress = emailAddress })
            .ShouldHaveValidationErrorFor(x => x.EmailAddress)
            .WithErrorMessage(message);

    [Fact]
    public void Password_reset_accepts_a_complete_request() =>
        new PasswordResetReqValidator()
            .TestValidate(new PasswordResetReq { UserId = Guid.NewGuid(), ResetCode = "ABC", Password = "x" })
            .ShouldNotHaveAnyValidationErrors();

    [Fact]
    public void Password_reset_requires_every_field()
    {
        var result = new PasswordResetReqValidator().TestValidate(new PasswordResetReq());

        result.ShouldHaveValidationErrorFor(x => x.UserId).WithErrorMessage("Invalid user id");
        result.ShouldHaveValidationErrorFor(x => x.ResetCode);
        result.ShouldHaveValidationErrorFor(x => x.Password);
    }

    [Fact]
    public void Update_password_requires_both_passwords()
    {
        var validator = new UpdatePasswordReqValidator();

        var result = validator.TestValidate(new UpdatePasswordReq());

        result.ShouldHaveValidationErrorFor(x => x.CurrentPassword);
        result.ShouldHaveValidationErrorFor(x => x.Password);
        validator.TestValidate(new UpdatePasswordReq { CurrentPassword = "x", Password = "y" })
            .ShouldNotHaveAnyValidationErrors();
    }
}
