namespace FacilityHub.UnitTests;

public class ConfigTests : IDisposable
{
    private readonly Dictionary<string, string?> _original = new()
    {
        ["DATABASE_URL"] = Environment.GetEnvironmentVariable("DATABASE_URL"),
        ["SECRET"] = Environment.GetEnvironmentVariable("SECRET"),
        ["FRONTEND_URL"] = Environment.GetEnvironmentVariable("FRONTEND_URL"),
        ["SERVICE_EMAIL"] = Environment.GetEnvironmentVariable("SERVICE_EMAIL"),
        ["CLOUDINARY_URL"] = Environment.GetEnvironmentVariable("CLOUDINARY_URL"),
        ["MAILGUN_DOMAIN"] = Environment.GetEnvironmentVariable("MAILGUN_DOMAIN"),
        ["MAILGUN_API_KEY"] = Environment.GetEnvironmentVariable("MAILGUN_API_KEY"),
        ["SENTRY_DSN"] = Environment.GetEnvironmentVariable("SENTRY_DSN"),
        ["TOKEN_ISSUER"] = Environment.GetEnvironmentVariable("TOKEN_ISSUER"),
        ["TOKEN_AUDIENCE"] = Environment.GetEnvironmentVariable("TOKEN_AUDIENCE")
    };

    public ConfigTests()
    {
        SetValidRequiredSettings();
        Environment.SetEnvironmentVariable("CLOUDINARY_URL", null);
        Environment.SetEnvironmentVariable("MAILGUN_DOMAIN", null);
        Environment.SetEnvironmentVariable("MAILGUN_API_KEY", null);
        Environment.SetEnvironmentVariable("SENTRY_DSN", null);
        Environment.SetEnvironmentVariable("TOKEN_ISSUER", null);
        Environment.SetEnvironmentVariable("TOKEN_AUDIENCE", null);
    }

    public void Dispose()
    {
        foreach (var (name, value) in _original)
            Environment.SetEnvironmentVariable(name, value);
    }

    [Fact]
    public void ValidateAcceptsTheRequiredSettingsAndEmptyOptionalOnes()
    {
        Config.Validate();
    }

    [Fact]
    public void IssuerAndAudienceUseTheCurrentDefaults()
    {
        Config.Issuer.Must().Be(Config.DefaultIssuer);
        Config.Audience.Must().Be(Config.DefaultAudience);
    }

    [Fact]
    public void IssuerAndAudienceCanBeConfigured()
    {
        Environment.SetEnvironmentVariable("TOKEN_ISSUER", "self-hosted.example");
        Environment.SetEnvironmentVariable("TOKEN_AUDIENCE", "self-hosted.example");

        Config.Issuer.Must().Be("self-hosted.example");
        Config.Audience.Must().Be("self-hosted.example");
    }

    [Theory]
    [InlineData("DATABASE_URL")]
    [InlineData("SECRET")]
    [InlineData("FRONTEND_URL")]
    [InlineData("SERVICE_EMAIL")]
    public void ValidateRequiresEachMandatorySetting(string name)
    {
        Environment.SetEnvironmentVariable(name, null);

        Ensure.Throws<InvalidOperationException>(Config.Validate)
            .WithMessageContaining($"{name} is required.");
    }

    [Fact]
    public void ValidateRejectsAShortSecret()
    {
        Environment.SetEnvironmentVariable("SECRET", "too-short");

        Ensure.Throws<InvalidOperationException>(Config.Validate)
            .WithMessageContaining("SECRET must be at least 32 characters.");
    }

    [Fact]
    public void ValidateRejectsAMalformedDatabaseUrl()
    {
        Environment.SetEnvironmentVariable("DATABASE_URL", "not-a-database-url");

        Ensure.Throws<InvalidOperationException>(Config.Validate)
            .WithMessageContaining("DATABASE_URL must be a PostgreSQL URL");
    }

    [Fact]
    public void ValidateRejectsAMalformedFrontendUrl()
    {
        Environment.SetEnvironmentVariable("FRONTEND_URL", "localhost:8080");

        Ensure.Throws<InvalidOperationException>(Config.Validate)
            .WithMessageContaining("FRONTEND_URL must be an absolute http or https URL.");
    }

    [Fact]
    public void ValidateRejectsAMalformedServiceEmail()
    {
        Environment.SetEnvironmentVariable("SERVICE_EMAIL", "not-an-email");

        Ensure.Throws<InvalidOperationException>(Config.Validate)
            .WithMessageContaining("SERVICE_EMAIL must be a valid email address.");
    }

    [Fact]
    public void ValidateRejectsAMalformedCloudinaryUrl()
    {
        Environment.SetEnvironmentVariable("CLOUDINARY_URL", "https://example.com/cloudinary");

        Ensure.Throws<InvalidOperationException>(Config.Validate)
            .WithMessageContaining("CLOUDINARY_URL must be a Cloudinary URL");
    }

    [Fact]
    public void ValidateRejectsAPartialMailgunConfiguration()
    {
        Environment.SetEnvironmentVariable("MAILGUN_DOMAIN", "mg.example.com");

        Ensure.Throws<InvalidOperationException>(Config.Validate)
            .WithMessageContaining("MAILGUN_DOMAIN and MAILGUN_API_KEY must both be set, or both left empty.");
    }

    [Fact]
    public void ValidateAcceptsCompleteOptionalHostedServiceSettings()
    {
        Environment.SetEnvironmentVariable("CLOUDINARY_URL", "cloudinary://key:secret@cloud-name");
        Environment.SetEnvironmentVariable("MAILGUN_DOMAIN", "mg.example.com");
        Environment.SetEnvironmentVariable("MAILGUN_API_KEY", "not-a-real-key");
        Environment.SetEnvironmentVariable("SENTRY_DSN", "https://example.ingest.sentry.io/1");

        Config.Validate();
    }

    private static void SetValidRequiredSettings()
    {
        Environment.SetEnvironmentVariable("DATABASE_URL",
            "postgres://facilityhub:facilityhub@localhost:5432/facilityhub");
        Environment.SetEnvironmentVariable("SECRET", "unit-tests-secret-of-at-least-32-chars");
        Environment.SetEnvironmentVariable("FRONTEND_URL", TestEnvironment.FrontendUrl);
        Environment.SetEnvironmentVariable("SERVICE_EMAIL", TestEnvironment.ServiceEmail);
    }
}
