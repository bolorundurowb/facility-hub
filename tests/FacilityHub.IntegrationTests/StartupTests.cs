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
    public async Task StartupAppliesEveryMigration()
    {
        var pending = await WithDatabase(async db => (await db.Database.GetPendingMigrationsAsync()).ToList());
        var applied = await WithDatabase(async db => (await db.Database.GetAppliedMigrationsAsync()).ToList());

        pending.Must().BeEmpty();
        applied.Must().NotBeEmpty();
    }

    [Fact]
    public void OnlyTheTestConfigurationIsLoaded()
    {
        Config.DbUrl.Must().Be(Api.DatabaseUrl);
        Config.Secret.Must().Be("integration-tests-secret-of-at-least-32-characters");
        Environment.GetEnvironmentVariable("SENTRY_DSN").Must().BeNullOrEmpty();
    }

    [Fact]
    public async Task HealthEndpointReportsAHealthyDatabase()
    {
        var health = await Api.CreateClient().GetAsync("/health").JsonAsync(200);

        health.Text("status").Must().Be("healthy");
    }

    [Fact]
    public async Task SwaggerDocumentDescribesTheApi()
    {
        var document = await Api.CreateClient().GetAsync("/swagger/v1/swagger.json").JsonAsync(200);

        document.GetProperty("paths").TryGetProperty("/api/issues/report", out _).Must().BeTrue();
    }

    [Fact]
    public async Task CorsAllowsTheConfiguredFrontendOrigin()
    {
        var allowed = await PreflightAsync("https://app.facilityhub.test");
        var rejected = await PreflightAsync("https://evil.example");

        var allowedOrigins = allowed.Headers.GetValues("Access-Control-Allow-Origin").ToList();
        allowedOrigins.Must().HaveCount(1);
        allowedOrigins.Single().Must().Be("https://app.facilityhub.test");
        rejected.Headers.Contains("Access-Control-Allow-Origin").Must().BeFalse();
    }

    [Theory]
    [InlineData("GET", "/api/facilities")]
    [InlineData("POST", "/api/facilities")]
    [InlineData("GET", "/api/facilities/{id}")]
    [InlineData("GET", "/api/facilities/{id}/documents")]
    [InlineData("POST", "/api/facilities/{id}/documents")]
    [InlineData("GET", "/api/facilities/{id}/documents/{id}/content")]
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
    [InlineData("GET", "/api/issues/{id}/documents/{id}/content")]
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
    public async Task EndpointRequiresAToken(string method, string path) =>
        await Api.CreateClient()
            .SendJsonAsync(new HttpMethod(method), path.Replace("{id}", Guid.NewGuid().ToString()))
            .StatusAsync(401);

    [Theory]
    [InlineData("valid", 200)]
    [InlineData("wrong secret", 401)]
    [InlineData("wrong issuer", 401)]
    [InlineData("wrong audience", 401)]
    [InlineData("expired", 401)]
    public async Task TokenMustBeGenuineAndCurrent(string variation, int expectedStatus)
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
