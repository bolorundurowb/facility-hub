using System.Security.Claims;
using FacilityHub.DataContext.Converters;
using FacilityHub.Extensions;
using FacilityHub.Models.Response;
using Microsoft.AspNetCore.Mvc;

namespace FacilityHub.UnitTests;

public class ExtensionsAndConfigTests
{
    [Theory]
    [InlineData("Ada Lovelace", "Ada", "Lovelace")]
    [InlineData("Ada", "Ada", "")]
    [InlineData("", "", "")]
    [InlineData("Ada King Lovelace", "Ada", "Lovelace")]
    [InlineData("Ada ", "Ada", "")]
    [InlineData(" Ada", "", "Ada")]
    public void SplitName_uses_the_first_and_last_space_separated_parts(string fullName, string firstName,
        string lastName) =>
        Assert.Equal((firstName, lastName), fullName.SplitName());

    [Theory]
    [InlineData("Ada@Example.COM", "  ada@example.com ", true)]
    [InlineData("ada@example.com", "grace@example.com", false)]
    [InlineData(null, "ada@example.com", false)]
    public void EmailEquals_ignores_case_and_surrounding_spaces(string? left, string? right, bool expected) =>
        Assert.Equal(expected, left.EmailEquals(right));

    [Fact]
    public void GetCallerId_reads_the_user_claim()
    {
        var userId = Guid.NewGuid();

        Assert.Equal(userId, Principal(new Claim("user", userId.ToString())).GetCallerId());
    }

    [Fact]
    public void GetCallerId_returns_an_empty_id_without_an_identity() =>
        Assert.Equal(Guid.Empty, new ClaimsPrincipal().GetCallerId());

    [Fact]
    public void GetCallerId_throws_when_the_claim_is_missing_or_malformed()
    {
        Assert.Throws<InvalidOperationException>(() => Principal().GetCallerId());
        Assert.Throws<FormatException>(() => Principal(new Claim("user", "not-a-guid")).GetCallerId());
    }

    [Fact]
    public void Validation_failures_are_formatted_as_412_with_the_first_error_and_no_quotes()
    {
        var context = new ActionContext();
        context.ModelState.AddModelError("Name", "'Name' must not be empty.");
        context.ModelState.AddModelError("Name", "A second error");
        context.ModelState.SetModelValue("Address", "valid", "valid");

        var result = context.Format();

        Assert.Equal(412, result.StatusCode);
        var error = Assert.Single(Assert.IsType<ValidationErrorRes>(result.Value).Errors);
        Assert.Equal("Name", error.Key);
        Assert.Equal("Name must not be empty.", error.Value);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(6)]
    [InlineData(500)]
    public void GenerateCode_uses_the_requested_length_and_no_easily_confused_characters(int length)
    {
        var code = Config.GenerateCode(length);

        Assert.Equal(length, code.Length);
        Assert.Matches("^[1-9A-Z]*$", code);
        Assert.DoesNotMatch("[05IOS]", code);
    }

    [Fact]
    public void DateTimeOffsets_are_converted_to_utc_in_both_directions()
    {
        var converter = new DateTimeOffsetConverter();
        var lagosTime = new DateTimeOffset(2024, 3, 1, 0, 30, 0, TimeSpan.FromHours(1));
        var utcTime = new DateTimeOffset(2024, 2, 29, 23, 30, 0, TimeSpan.Zero);

        // DateTimeOffset equality ignores the offset, so it is checked separately.
        var stored = Assert.IsType<DateTimeOffset>(converter.ConvertToProvider(lagosTime));
        Assert.Equal(utcTime, stored);
        Assert.Equal(TimeSpan.Zero, stored.Offset);

        var loaded = Assert.IsType<DateTimeOffset>(converter.ConvertFromProvider(lagosTime));
        Assert.Equal(utcTime, loaded);
        Assert.Equal(TimeSpan.Zero, loaded.Offset);
    }

    private static ClaimsPrincipal Principal(params Claim[] claims) => new(new ClaimsIdentity(claims));
}
