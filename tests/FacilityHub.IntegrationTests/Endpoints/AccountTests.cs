using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using FacilityHub.IntegrationTests.Infrastructure;
using FacilityHub.Models.Email;
using Microsoft.EntityFrameworkCore;

namespace FacilityHub.IntegrationTests.Endpoints;

public class AccountTests(ApiFixture api) : IntegrationTest(api)
{
    [Fact]
    public async Task RegisteredUserCanLogInAndUseTheToken()
    {
        var emailAddress = NewEmailAddress();
        var user = await RegisterAsync("Ada", "Lovelace", emailAddress);

        var login = await LoginAsync($"  {emailAddress.ToUpperInvariant()} ", Password).JsonAsync(200);

        login.GetProperty("user").Id().Must().Be(user.Id);
        login.GetProperty("expiresAt").GetDateTimeOffset()
            .Must().BeWithin(TimeSpan.FromMinutes(1), DateTimeOffset.UtcNow.AddDays(7));

        user.Client.DefaultRequestHeaders.Authorization = new("Bearer", login.Text("token"));
        var profile = await user.GetAsync("/api/users/current").JsonAsync(200);
        profile.Text("emailAddress").Must().Be(emailAddress);
        profile.Text("firstName").Must().Be("Ada");
        profile.Text("lastName").Must().Be("Lovelace");
        profile.TryGetProperty("passwordHash", out _).Must().BeFalse();
    }

    [Fact]
    public async Task RegisteringTheSameEmailAddressTwiceIsAConflict()
    {
        var user = await RegisterAsync();

        await PostAnonymouslyAsync("/api/auth/register",
                new { emailAddress = user.EmailAddress.ToUpperInvariant(), password = "x" })
            .MessageAsync(409, "User account already exists");
    }

    [Fact]
    public async Task LoginDoesNotRevealWhetherAnAccountExists()
    {
        var user = await RegisterAsync();

        await LoginAsync(user.EmailAddress, "wrong").MessageAsync(400, "Invalid email address or password");
        await LoginAsync(NewEmailAddress(), "wrong").MessageAsync(400, "Invalid email address or password");
    }

    [Theory]
    [InlineData("login", new[] { "EmailAddress", "Password" })]
    [InlineData("register", new[] { "EmailAddress", "Password" })]
    [InlineData("request-password-reset", new[] { "EmailAddress" })]
    [InlineData("reset-password", new[] { "Password", "ResetCode", "UserId" })]
    public async Task EmptyRequestsFailValidationWith412(string endpoint, string[] invalidFields)
    {
        var body = new { userId = Guid.Empty, emailAddress = "", password = "", resetCode = "" };

        (await PostAnonymouslyAsync($"/api/auth/{endpoint}", body).InvalidFieldsAsync()).Must()
            .BeSequenceEqual(invalidFields);
    }

    [Fact]
    public async Task MalformedJsonIsAlsoReportedAs412()
    {
        using var content = new StringContent("{ not json", Encoding.UTF8, "application/json");

        await Api.CreateClient().PostAsync("/api/auth/login", content).StatusAsync(412);
    }

    [Fact]
    public async Task PasswordCanBeResetOnceWithTheEmailedLink()
    {
        var user = await RegisterAsync();

        await RequestResetAsync(user.EmailAddress).StatusAsync(204);

        var emails = Api.Emails.SentTo(user.EmailAddress);
        emails.Must().HaveCount(1);
        var (userId, resetCode) = ReadResetLink(emails.Single());
        userId.Must().Be(user.Id);
        var reset = new { userId, resetCode, password = "new-password" };
        await PostAnonymouslyAsync("/api/auth/reset-password", reset).StatusAsync(204);

        await LoginAsync(user.EmailAddress, "new-password").StatusAsync(200);
        await LoginAsync(user.EmailAddress, Password).StatusAsync(400);
        Api.Emails.SentTo(user.EmailAddress).Must()
            .Contain(x => x.Subject == "Your password has been changed");
        await PostAnonymouslyAsync("/api/auth/reset-password", reset).MessageAsync(400, "Invalid request");
    }

    [Fact]
    public async Task ASecondResetRequestReplacesTheFirstCode()
    {
        var user = await RegisterAsync();
        await RequestResetAsync(user.EmailAddress).StatusAsync(204);
        await RequestResetAsync(user.EmailAddress).StatusAsync(204);

        var codes = Api.Emails.SentTo(user.EmailAddress).Select(x => ReadResetLink(x).ResetCode).ToList();

        codes.Must().HaveCount(2);
        await ResetPasswordAsync(user.Id, codes[0]).StatusAsync(400);
        await ResetPasswordAsync(user.Id, codes[1]).StatusAsync(204);
    }

    [Fact]
    public async Task PasswordResetRejectsAWrongCodeAndAnUnknownUserInTheSameWay()
    {
        var user = await RegisterAsync();
        await RequestResetAsync(user.EmailAddress).StatusAsync(204);

        await ResetPasswordAsync(user.Id, "WRONG").MessageAsync(400, "Invalid request");
        await ResetPasswordAsync(Guid.NewGuid(), "WRONG").MessageAsync(400, "Invalid request");
    }

    [Fact]
    public async Task RequestingAResetForAnUnknownEmailAddressDoesNotRevealThat()
    {
        var emailAddress = NewEmailAddress();

        await RequestResetAsync(emailAddress).StatusAsync(204);

        Api.Emails.SentTo(emailAddress).Must().BeEmpty();
    }

    [Theory]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public async Task PasswordResetNormalisesEmailAddress(
        bool uppercase, bool surroundingSpaces)
    {
        var user = await RegisterAsync();

        var emailAddress = uppercase
            ? user.EmailAddress.ToUpperInvariant()
            : user.EmailAddress;

        if (surroundingSpaces)
        {
            emailAddress = $" {emailAddress} ";
        }

        await RequestResetAsync(emailAddress).StatusAsync(204);

        Api.Emails.SentTo(user.EmailAddress).Must().HaveCount(1);
    }

    [Fact]
    public async Task ProfileUpdateReplacesEveryFieldIncludingWithNull()
    {
        var user = await RegisterAsync("Ada", "Lovelace");

        await user.PutAsync("/api/users/current", new { firstName = "Augusta", phoneNumber = "0700" }).StatusAsync(200);

        var profile = await user.GetAsync("/api/users/current").JsonAsync(200);
        profile.Text("firstName").Must().Be("Augusta");
        profile.Text("lastName").Must().BeNull();
        profile.Text("phoneNumber").Must().Be("0700");
    }

    [Fact]
    public async Task PasswordChangeRequiresTheCurrentPassword()
    {
        var user = await RegisterAsync();

        await user.PutAsync("/api/users/current/password", new { currentPassword = "wrong", password = "new" })
            .MessageAsync(400, "Invalid current password");
        await LoginAsync(user.EmailAddress, Password).StatusAsync(200);

        await user.PutAsync("/api/users/current/password", new { currentPassword = Password, password = "new" })
            .StatusAsync(204);
        await LoginAsync(user.EmailAddress, "new").StatusAsync(200);
        await LoginAsync(user.EmailAddress, Password).StatusAsync(400);
    }

    [Fact]
    public async Task PasswordChangeValidatesBothFields()
    {
        var user = await RegisterAsync();

        var invalidFields = await user
            .PutAsync("/api/users/current/password", new { currentPassword = "", password = "" })
            .InvalidFieldsAsync();

        invalidFields.Must().BeSequenceEqual(["CurrentPassword", "Password"]);
    }

    [Fact]
    public async Task UserEndpointsReturn401WhenTheAccountNoLongerExists()
    {
        var user = await RegisterDeletedUserAsync();

        await user.GetAsync("/api/users/current").StatusAsync(401);
        await user.PutAsync("/api/users/current", new { firstName = "Ada" }).StatusAsync(401);
        await user.PutAsync("/api/users/current/password", new { currentPassword = "x", password = "y" })
            .StatusAsync(401);
    }

    private Task<HttpResponseMessage> PostAnonymouslyAsync(string path, object body) =>
        Api.CreateClient().SendJsonAsync(HttpMethod.Post, path, body);

    private Task<HttpResponseMessage> LoginAsync(string emailAddress, string password) =>
        PostAnonymouslyAsync("/api/auth/login", new { emailAddress, password });

    private Task<HttpResponseMessage> RequestResetAsync(string emailAddress) =>
        PostAnonymouslyAsync("/api/auth/request-password-reset", new { emailAddress });

    private Task<HttpResponseMessage> ResetPasswordAsync(Guid userId, string resetCode) =>
        PostAnonymouslyAsync("/api/auth/reset-password", new { userId, resetCode, password = "new-password" });

    private static (Guid UserId, string ResetCode) ReadResetLink(EmailMessage email)
    {
        var link = Regex.Match(WebUtility.HtmlDecode(email.Content),
            @"https://app\.facilityhub\.test/auth/reset-password\?user-ref=([0-9a-f-]+)&reset-code=(\w+)");
        if (!link.Success)
            Ensure.Fail("The email does not contain a reset link.");
        return (Guid.Parse(link.Groups[1].Value), link.Groups[2].Value);
    }
}
