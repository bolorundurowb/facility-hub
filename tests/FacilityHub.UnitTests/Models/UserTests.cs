using FacilityHub.Models.Data;

namespace FacilityHub.UnitTests.Models;

public class UserTests
{
    [Fact]
    public void EmailAddressIsTrimmedAndLowerCased()
    {
        var user = new User("  Ada@Example.COM ", "password");

        user.EmailAddress.Must().Be("ada@example.com");
    }

    [Fact]
    public void PasswordIsHashedAndOnlyTheExactPasswordVerifies()
    {
        var user = new User("ada@example.com", "correct-password");

        user.PasswordHash.Must().NotContain("correct-password");
        user.VerifyPassword("correct-password").Must().BeTrue();
        user.VerifyPassword("Correct-Password").Must().BeFalse();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void BlankPasswordsNeverVerify(string? password)
    {
        var user = new User("ada@example.com", "   ");

        user.VerifyPassword(password!).Must().BeFalse();
    }

    [Fact]
    public void PasswordHashesAreSalted()
    {
        var first = new User("ada@example.com", "same-password");
        var second = new User("grace@example.com", "same-password");

        first.PasswordHash.Must().NotBe(second.PasswordHash);
    }

    [Theory]
    [InlineData("Ada", "Lovelace", "Ada Lovelace")]
    [InlineData("Ada", null, "Ada")]
    [InlineData(null, "Lovelace", "Lovelace")]
    [InlineData(null, null, "")]
    public void FullNameOmitsMissingParts(string? firstName, string? lastName, string expected) =>
        TestData.User(firstName, lastName).FullName().Must().Be(expected);

    [Fact]
    public void ResetCodeMustMatchExactly()
    {
        var user = TestData.User();
        user.SetResetCode();

        user.ResetCode!.Must().HaveLength(8);
        user.ValidateResetCode(user.ResetCode!).Must().BeTrue();
        user.ValidateResetCode(user.ResetCode + "X").Must().BeFalse();
    }

    [Fact]
    public void ResettingThePasswordReplacesItAndConsumesTheCode()
    {
        var user = TestData.User();
        user.SetResetCode();
        var code = user.ResetCode!;

        user.ResetPassword("new-password");

        user.VerifyPassword("new-password").Must().BeTrue();
        user.VerifyPassword("correct-password").Must().BeFalse();
        user.ResetCode.Must().BeNull();
        user.ValidateResetCode(code).Must().BeFalse();
    }

    [Fact]
    public void UpdatingThePasswordKeepsAPendingResetCode()
    {
        var user = TestData.User();
        user.SetResetCode();

        user.UpdatePassword("new-password");

        user.VerifyPassword("new-password").Must().BeTrue();
        user.ResetCode.Must().NotBeNull();
    }

    [Fact]
    public void ResetResetCodeClearsTheCode()
    {
        var user = TestData.User();
        user.SetResetCode();

        user.ResetResetCode();

        user.ResetCode.Must().BeNull();
    }
}
