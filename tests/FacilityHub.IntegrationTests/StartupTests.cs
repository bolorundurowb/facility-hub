using System.IdentityModel.Tokens.Jwt;
using System.Net.Http.Headers;
using System.Security.Claims;
using System.Text;
using FacilityHub.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

namespace FacilityHub.IntegrationTests;

public class StartupTests(ApiFixture api) : IntegrationTest(api)
{
    // DatabaseMigrationService logs migration failures without stopping the app, so this needs its own check.
    [Fact]
    public async Task Startup_applies_every_migration()
    {
        var pending = await WithDatabase(async db => (await db.Database.GetPendingMigrationsAsync()).ToList());
        var applied = await WithDatabase(async db => (await db.Database.GetAppliedMigrationsAsync()).ToList());

        Assert.Empty(pending);
        Assert.NotEmpty(applied);
    }

    [Fact]
    public void Only_the_test_configuration_is_loaded()
    {
        Assert.Equal(Api.DatabaseUrl, Config.DbUrl);
        Assert.Equal("integration-tests-secret-of-at-least-32-characters", Config.Secret);
        Assert.True(string.IsNullOrEmpty(Environment.GetEnvironmentVariable("SENTRY_DSN")));
    }

    [Fact]
    public async Task Swagger_document_describes_the_api()
    {
        var document = await Api.CreateClient().GetAsync("/swagger/v1/swagger.json").JsonAsync(200);

        Assert.True(document.GetProperty("paths").TryGetProperty("/api/issues/report", out _));
    }

    [Fact]
    public async Task Cors_allows_the_configured_frontend_origin()
    {
        var allowed = await PreflightAsync("https://app.facilityhub.test");
        var rejected = await PreflightAsync("https://evil.example");

        Assert.Equal("https://app.facilityhub.test", allowed.Headers.GetValues("Access-Control-Allow-Origin").Single());
        Assert.False(rejected.Headers.Contains("Access-Control-Allow-Origin"));
    }

    [Theory]
    [InlineData("GET", "/api/facilities")]
    [InlineData("POST", "/api/facilities")]
    [InlineData("GET", "/api/facilities/{id}")]
    [InlineData("GET", "/api/facilities/{id}/documents")]
    [InlineData("POST", "/api/facilities/{id}/documents")]
    [InlineData("DELETE", "/api/facilities/{id}/documents/{id}")]
    [InlineData("GET", "/api/facilities/{id}/issues")]
    [InlineData("POST", "/api/invitations/manager")]
    [InlineData("POST", "/api/invitations/owner")]
    [InlineData("POST", "/api/invitations/tenant")]
    [InlineData("POST", "/api/invitations/{id}/claim")]
    [InlineData("GET", "/api/issues")]
    [InlineData("GET", "/api/issues/{id}")]
    [InlineData("POST", "/api/issues/report")]
    [InlineData("GET", "/api/issues/{id}/documents")]
    [InlineData("POST", "/api/issues/{id}/documents")]
    [InlineData("DELETE", "/api/issues/{id}/documents/{id}")]
    [InlineData("GET", "/api/issues/{id}/logs")]
    [InlineData("PATCH", "/api/issues/{id}/validate")]
    [InlineData("PATCH", "/api/issues/{id}/schedule-repair")]
    [InlineData("PATCH", "/api/issues/{id}/mark-as-duplicate")]
    [InlineData("PATCH", "/api/issues/{id}/mark-as-repaired")]
    [InlineData("PATCH", "/api/issues/{id}/close")]
    [InlineData("GET", "/api/statistics")]
    [InlineData("GET", "/api/users/current")]
    [InlineData("PUT", "/api/users/current")]
    [InlineData("PUT", "/api/users/current/password")]
    public async Task Endpoint_requires_a_token(string method, string path) =>
        await Api.CreateClient()
            .SendJsonAsync(new HttpMethod(method), path.Replace("{id}", Guid.NewGuid().ToString()))
            .StatusAsync(401);

    [Theory]
    [InlineData("valid", 200)]
    [InlineData("wrong secret", 401)]
    [InlineData("wrong issuer", 401)]
    [InlineData("wrong audience", 401)]
    [InlineData("expired", 401)]
    public async Task Token_must_be_genuine_and_current(string variation, int expectedStatus)
    {
        var user = await RegisterAsync();
        var secret = variation == "wrong secret" ? "another-secret-of-at-least-32-characters" : Config.Secret;
        // The default validation allows five minutes of clock difference.
        var expiry = variation == "expired" ? DateTime.UtcNow.AddHours(-1) : DateTime.UtcNow.AddHours(1);
        var token = new JwtSecurityToken(
            variation == "wrong issuer" ? "someone-else" : Config.Issuer,
            variation == "wrong audience" ? "someone-else" : Config.Audience,
            [new Claim("user", user.Id.ToString())],
            expires: expiry,
            signingCredentials: new SigningCredentials(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret)),
                SecurityAlgorithms.HmacSha256));
        var client = Api.CreateClient();
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", new JwtSecurityTokenHandler().WriteToken(token));

        await client.GetAsync("/api/users/current").StatusAsync(expectedStatus);
    }

    private Task<HttpResponseMessage> PreflightAsync(string origin)
    {
        var request = new HttpRequestMessage(HttpMethod.Options, "/api/facilities");
        request.Headers.Add("Origin", origin);
        request.Headers.Add("Access-Control-Request-Method", "GET");
        return Api.CreateClient().SendAsync(request);
    }
}
