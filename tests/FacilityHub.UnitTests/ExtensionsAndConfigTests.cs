using System.Security.Claims;
using System.Text.RegularExpressions;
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
    public void SplitNameUsesTheFirstAndLastSpaceSeparatedParts(string fullName, string firstName,
        string lastName) =>
        fullName.SplitName().Must().Be((firstName, lastName));

    [Theory]
    [InlineData("Ada@Example.COM", "  ada@example.com ", true)]
    [InlineData("ada@example.com", "grace@example.com", false)]
    [InlineData(null, "ada@example.com", false)]
    public void EmailEqualsIgnoresCaseAndSurroundingSpaces(string? left, string? right, bool expected) =>
        left.EmailEquals(right).Must().Be(expected);

    [Fact]
    public void GetCallerIdReadsTheUserClaim()
    {
        var userId = Guid.NewGuid();

        Principal(new Claim("user", userId.ToString())).GetCallerId().Must().Be(userId);
    }

    [Fact]
    public void GetCallerIdReturnsAnEmptyIdWithoutAnIdentity() =>
        new ClaimsPrincipal().GetCallerId().Must().BeEmpty();

    [Fact]
    public void GetCallerIdThrowsWhenTheClaimIsMissingOrMalformed()
    {
        Ensure.Throws<InvalidOperationException>(() => Principal().GetCallerId());
        Ensure.Throws<FormatException>(() => Principal(new Claim("user", "not-a-guid")).GetCallerId());
    }

    [Fact]
    public void ValidationFailuresAreFormattedAs412WithTheFirstErrorAndNoQuotes()
    {
        var context = new ActionContext();
        context.ModelState.AddModelError("Name", "'Name' must not be empty.");
        context.ModelState.AddModelError("Name", "A second error");
        context.ModelState.SetModelValue("Address", "valid", "valid");

        var result = context.Format();

        result.StatusCode.VerifyNullable().NotBeNull();
        result.StatusCode!.Value.Must().Be(412);
        result.Value.Must().BeOfType<ValidationErrorRes>();
        var errors = ((ValidationErrorRes)result.Value!).Errors;
        errors.Must().HaveCount(1);
        var error = errors.Single();
        error.Key.Must().Be("Name");
        error.Value.Must().Be("Name must not be empty.");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(6)]
    [InlineData(500)]
    public void GenerateCodeUsesTheRequestedLengthAndNoEasilyConfusedCharacters(int length)
    {
        var code = Config.GenerateCode(length);

        code.Must().HaveLength(length);
        code.Must().Match("^[1-9A-Z]*$");
        Ensure.Expression(!Regex.IsMatch(code, "[05IOS]"));
    }

    [Fact]
    public void DateTimeOffsetsAreConvertedToUtcInBothDirections()
    {
        var converter = new DateTimeOffsetConverter();
        var lagosTime = new DateTimeOffset(2024, 3, 1, 0, 30, 0, TimeSpan.FromHours(1));
        var utcTime = new DateTimeOffset(2024, 2, 29, 23, 30, 0, TimeSpan.Zero);

        // DateTimeOffset equality ignores the offset, so it is checked separately.
        var storedValue = converter.ConvertToProvider(lagosTime);
        storedValue.Must().BeOfType<DateTimeOffset>();
        var stored = (DateTimeOffset)storedValue!;
        stored.Must().Be(utcTime);
        stored.Offset.Must().Be(TimeSpan.Zero);

        var loadedValue = converter.ConvertFromProvider(lagosTime);
        loadedValue.Must().BeOfType<DateTimeOffset>();
        var loaded = (DateTimeOffset)loadedValue!;
        loaded.Must().Be(utcTime);
        loaded.Offset.Must().Be(TimeSpan.Zero);
    }

    private static ClaimsPrincipal Principal(params Claim[] claims) => new(new ClaimsIdentity(claims));
}
