using FacilityHub.Models.Data;

namespace FacilityHub.UnitTests.Models;

public class UserTests
{
    [Fact]
    public void Email_address_is_trimmed_and_lower_cased()
    {
        var user = new User("  Ada@Example.COM ", "password");

        Assert.Equal("ada@example.com", user.EmailAddress);
    }

    [Fact]
    public void Password_is_hashed_and_only_the_exact_password_verifies()
    {
        var user = new User("ada@example.com", "correct-password");

        Assert.DoesNotContain("correct-password", user.PasswordHash);
        Assert.True(user.VerifyPassword("correct-password"));
        Assert.False(user.VerifyPassword("Correct-Password"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Blank_passwords_never_verify(string? password)
    {
        var user = new User("ada@example.com", "   ");

        Assert.False(user.VerifyPassword(password!));
    }

    [Fact]
    public void Password_hashes_are_salted()
    {
        var first = new User("ada@example.com", "same-password");
        var second = new User("grace@example.com", "same-password");

        Assert.NotEqual(first.PasswordHash, second.PasswordHash);
    }

    [Theory]
    [InlineData("Ada", "Lovelace", "Ada Lovelace")]
    [InlineData("Ada", null, "Ada")]
    [InlineData(null, "Lovelace", "Lovelace")]
    [InlineData(null, null, "")]
    public void FullName_omits_missing_parts(string? firstName, string? lastName, string expected) =>
        Assert.Equal(expected, TestData.User(firstName, lastName).FullName());

    [Fact]
    public void Reset_code_must_match_exactly()
    {
        var user = TestData.User();
        user.SetResetCode();

        Assert.Equal(8, user.ResetCode!.Length);
        Assert.True(user.ValidateResetCode(user.ResetCode));
        Assert.False(user.ValidateResetCode(user.ResetCode + "X"));
    }

    [Fact]
    public void Resetting_the_password_replaces_it_and_consumes_the_code()
    {
        var user = TestData.User();
        user.SetResetCode();
        var code = user.ResetCode!;

        user.ResetPassword("new-password");

        Assert.True(user.VerifyPassword("new-password"));
        Assert.False(user.VerifyPassword("correct-password"));
        Assert.Null(user.ResetCode);
        Assert.False(user.ValidateResetCode(code));
    }

    [Fact]
    public void Updating_the_password_keeps_a_pending_reset_code()
    {
        var user = TestData.User();
        user.SetResetCode();

        user.UpdatePassword("new-password");

        Assert.True(user.VerifyPassword("new-password"));
        Assert.NotNull(user.ResetCode);
    }

    [Fact]
    public void ResetResetCode_clears_the_code()
    {
        var user = TestData.User();
        user.SetResetCode();

        user.ResetResetCode();

        Assert.Null(user.ResetCode);
    }
}
