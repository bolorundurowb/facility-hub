using System.Net.Mail;
using System.Text;
using dotenv.net.Utilities;
using UriCredentialParser;

namespace FacilityHub;

public static class Config
{
    public const string DefaultIssuer = "facilityhub.africa";

    public const string DefaultAudience = "facilityhub.africa";

    public const int MinimumSecretLength = 32;

    private static readonly Random Random = new();

    public static string DbUrl => EnvReader.GetStringValue("DATABASE_URL");

    public static string Secret => EnvReader.GetStringValue("SECRET");

    public static string FrontendUrl => EnvReader.GetStringValue("FRONTEND_URL");

    public static string Audience => OptionalValue("TOKEN_AUDIENCE") ?? DefaultAudience;

    public static string Issuer => OptionalValue("TOKEN_ISSUER") ?? DefaultIssuer;

    public const long MaxDocumentSize = 10 * 1024 * 1024; // 10MB

    public static readonly string[] AcceptedIssueEvidenceFileExtensions =
        [".jpg", ".jpeg", ".png", ".svg", ".webp", ".hevc", ".pdf", ".mp4", ".avi"];

    public static readonly string[] AcceptedDocumentFileExtensions =
        [".jpg", ".jpeg", ".png", ".doc", ".docx", ".pdf", ".xls", ".xlsx"];

    /// <summary>
    /// Stops startup when a required setting is missing or a supplied setting cannot be used.
    /// Cloudinary, Mailgun and Sentry stay optional so the application can start without those accounts.
    /// </summary>
    public static void Validate()
    {
        var errors = new List<string>();

        Require(errors, "DATABASE_URL", out var databaseUrl);
        if (databaseUrl is not null)
            ValidateDatabaseUrl(errors, databaseUrl);

        var secret = Environment.GetEnvironmentVariable("SECRET");
        if (string.IsNullOrWhiteSpace(secret))
            errors.Add("SECRET is required.");
        else if (secret.Length < MinimumSecretLength)
            errors.Add($"SECRET must be at least {MinimumSecretLength} characters.");

        Require(errors, "FRONTEND_URL", out var frontendUrl);
        if (frontendUrl is not null)
            ValidateHttpUrl(errors, "FRONTEND_URL", frontendUrl);

        Require(errors, "SERVICE_EMAIL", out var serviceEmail);
        if (serviceEmail is not null && !IsEmailAddress(serviceEmail))
            errors.Add("SERVICE_EMAIL must be a valid email address.");

        var cloudinaryUrl = OptionalValue("CLOUDINARY_URL");
        if (cloudinaryUrl is not null)
            ValidateCloudinaryUrl(errors, cloudinaryUrl);

        var mailgunDomain = OptionalValue("MAILGUN_DOMAIN");
        var mailgunApiKey = OptionalValue("MAILGUN_API_KEY");
        if (mailgunDomain is not null ^ mailgunApiKey is not null)
            errors.Add("MAILGUN_DOMAIN and MAILGUN_API_KEY must both be set, or both left empty.");

        var sentryDsn = OptionalValue("SENTRY_DSN");
        if (sentryDsn is not null)
            ValidateHttpUrl(errors, "SENTRY_DSN", sentryDsn);

        if (errors.Count == 0)
            return;

        throw new InvalidOperationException(
            "Facility Hub cannot start because the configuration is invalid:" +
            Environment.NewLine +
            string.Join(Environment.NewLine, errors.Select(error => $"- {error}")));
    }

    public static string GenerateCode(int length = 6)
    {
        const string source = "12346789ABCDEFGHJKLMNPQRTUVWXYZ";
        var output = new StringBuilder();

        for (var i = 0; i < length; i++)
        {
            var index = Random.Next(0, source.Length);
            output.Append(source[index]);
        }

        return output.ToString();
    }

    private static void Require(List<string> errors, string name, out string? value)
    {
        value = OptionalValue(name);
        if (value is null)
            errors.Add($"{name} is required.");
    }

    private static string? OptionalValue(string name)
    {
        var value = Environment.GetEnvironmentVariable(name);
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }

    private static void ValidateDatabaseUrl(List<string> errors, string databaseUrl)
    {
        if (!CredentialsParser.TryParse(databaseUrl, out var parameters) ||
            parameters is null ||
            string.IsNullOrWhiteSpace(parameters.HostName) ||
            string.IsNullOrWhiteSpace(parameters.DatabasePath) ||
            (parameters.Scheme is not "postgres" and not "postgresql"))
        {
            errors.Add("DATABASE_URL must be a PostgreSQL URL such as postgres://user:password@host:5432/database.");
        }
    }

    private static void ValidateHttpUrl(List<string> errors, string name, string value)
    {
        if (!Uri.TryCreate(value, UriKind.Absolute, out var uri) ||
            (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
        {
            errors.Add($"{name} must be an absolute http or https URL.");
        }
    }

    private static void ValidateCloudinaryUrl(List<string> errors, string cloudinaryUrl)
    {
        if (!Uri.TryCreate(cloudinaryUrl, UriKind.Absolute, out var uri) ||
            !string.Equals(uri.Scheme, "cloudinary", StringComparison.OrdinalIgnoreCase) ||
            string.IsNullOrWhiteSpace(uri.Host))
        {
            errors.Add("CLOUDINARY_URL must be a Cloudinary URL such as cloudinary://<key>:<secret>@<cloud-name>.");
        }
    }

    private static bool IsEmailAddress(string value)
    {
        try
        {
            _ = new MailAddress(value);
            return value.Contains('@');
        }
        catch (FormatException)
        {
            return false;
        }
    }
}
