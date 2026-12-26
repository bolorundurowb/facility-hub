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
    public async Task Registered_user_can_log_in_and_use_the_token()
    {
        var emailAddress = NewEmailAddress();
        var user = await RegisterAsync("Ada", "Lovelace", emailAddress);

        var login = await LoginAsync($"  {emailAddress.ToUpperInvariant()} ", Password).JsonAsync(200);

        Assert.Equal(user.Id, login.GetProperty("user").Id());
        Assert.Equal(DateTimeOffset.UtcNow.AddDays(7), login.GetProperty("expiresAt").GetDateTimeOffset(),
            TimeSpan.FromMinutes(1));

        user.Client.DefaultRequestHeaders.Authorization = new("Bearer", login.Text("token"));
        var profile = await user.GetAsync("/api/users/current").JsonAsync(200);
        Assert.Equal(emailAddress, profile.Text("emailAddress"));
        Assert.Equal("Ada", profile.Text("firstName"));
        Assert.Equal("Lovelace", profile.Text("lastName"));
        Assert.False(profile.TryGetProperty("passwordHash", out _));
    }

    [Fact]
    public async Task Registering_the_same_email_address_twice_is_a_conflict()
    {
        var user = await RegisterAsync();

        await PostAnonymouslyAsync("/api/auth/register",
                new { emailAddress = user.EmailAddress.ToUpperInvariant(), password = "x" })
            .MessageAsync(409, "User account already exists");
    }

    [Fact]
    public async Task Known_defect_login_status_reveals_whether_an_account_exists()
    {
        var user = await RegisterAsync();

        await LoginAsync(user.EmailAddress, "wrong").MessageAsync(400, "Invalid email address or password");
        await LoginAsync(NewEmailAddress(), "wrong").MessageAsync(404, "Invalid email address or password");
    }

    [Theory]
    [InlineData("login", new[] { "EmailAddress", "Password" })]
    [InlineData("register", new[] { "EmailAddress", "Password" })]
    [InlineData("request-password-reset", new[] { "EmailAddress" })]
    [InlineData("reset-password", new[] { "Password", "ResetCode", "UserId" })]
    public async Task Empty_requests_fail_validation_with_412(string endpoint, string[] invalidFields)
    {
        var body = new { userId = Guid.Empty, emailAddress = "", password = "", resetCode = "" };

        Assert.Equal(invalidFields, await PostAnonymouslyAsync($"/api/auth/{endpoint}", body).InvalidFieldsAsync());
    }

    [Fact]
    public async Task Malformed_json_is_also_reported_as_412()
    {
        using var content = new StringContent("{ not json", Encoding.UTF8, "application/json");

        await Api.CreateClient().PostAsync("/api/auth/login", content).StatusAsync(412);
    }

    [Fact]
    public async Task Password_can_be_reset_once_with_the_emailed_link()
    {
        var user = await RegisterAsync();

        await RequestResetAsync(user.EmailAddress).StatusAsync(204);

        var (userId, resetCode) = ReadResetLink(Assert.Single(Api.Emails.SentTo(user.EmailAddress)));
        Assert.Equal(user.Id, userId);
        var reset = new { userId, resetCode, password = "new-password" };
        await PostAnonymouslyAsync("/api/auth/reset-password", reset).StatusAsync(204);

        await LoginAsync(user.EmailAddress, "new-password").StatusAsync(200);
        await LoginAsync(user.EmailAddress, Password).StatusAsync(400);
        Assert.Contains(Api.Emails.SentTo(user.EmailAddress), x => x.Subject == "Your password has been changed");
        await PostAnonymouslyAsync("/api/auth/reset-password", reset).MessageAsync(400, "Invalid request");
    }

    [Fact]
    public async Task A_second_reset_request_replaces_the_first_code()
    {
        var user = await RegisterAsync();
        await RequestResetAsync(user.EmailAddress).StatusAsync(204);
        await RequestResetAsync(user.EmailAddress).StatusAsync(204);

        var codes = Api.Emails.SentTo(user.EmailAddress).Select(x => ReadResetLink(x).ResetCode).ToList();

        Assert.Equal(2, codes.Count);
        await ResetPasswordAsync(user.Id, codes[0]).StatusAsync(400);
        await ResetPasswordAsync(user.Id, codes[1]).StatusAsync(204);
    }

    [Fact]
    public async Task Password_reset_rejects_a_wrong_code_and_an_unknown_user_in_the_same_way()
    {
        var user = await RegisterAsync();
        await RequestResetAsync(user.EmailAddress).StatusAsync(204);

        await ResetPasswordAsync(user.Id, "WRONG").MessageAsync(400, "Invalid request");
        await ResetPasswordAsync(Guid.NewGuid(), "WRONG").MessageAsync(400, "Invalid request");
    }

    [Fact]
    public async Task Requesting_a_reset_for_an_unknown_email_address_does_not_reveal_that()
    {
        var emailAddress = NewEmailAddress();

        await RequestResetAsync(emailAddress).StatusAsync(204);

        Assert.Empty(Api.Emails.SentTo(emailAddress));
    }

    [Fact]
    public async Task Known_defect_reset_request_ignores_an_email_address_with_surrounding_spaces()
    {
        var user = await RegisterAsync();

        // Login trims the address, but the reset request only changes it to lower case.
        await RequestResetAsync($" {user.EmailAddress} ").StatusAsync(204);
        Assert.Empty(Api.Emails.SentTo(user.EmailAddress));

        await RequestResetAsync(user.EmailAddress.ToUpperInvariant()).StatusAsync(204);
        Assert.Single(Api.Emails.SentTo(user.EmailAddress));
    }

    [Fact]
    public async Task Profile_update_replaces_every_field_including_with_null()
    {
        var user = await RegisterAsync("Ada", "Lovelace");

        await user.PutAsync("/api/users/current", new { firstName = "Augusta", phoneNumber = "0700" }).StatusAsync(200);

        var profile = await user.GetAsync("/api/users/current").JsonAsync(200);
        Assert.Equal("Augusta", profile.Text("firstName"));
        Assert.Null(profile.Text("lastName"));
        Assert.Equal("0700", profile.Text("phoneNumber"));
    }

    [Fact]
    public async Task Password_change_requires_the_current_password()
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
    public async Task Password_change_validates_both_fields()
    {
        var user = await RegisterAsync();

        var invalidFields = await user
            .PutAsync("/api/users/current/password", new { currentPassword = "", password = "" })
            .InvalidFieldsAsync();

        Assert.Equal(["CurrentPassword", "Password"], invalidFields);
    }

    [Fact]
    public async Task User_endpoints_return_401_when_the_account_no_longer_exists()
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
        Assert.True(link.Success, "The email does not contain a reset link.");
        return (Guid.Parse(link.Groups[1].Value), link.Groups[2].Value);
    }
}
