namespace FacilityHub;

/// <summary>
/// Reads STORAGE_PROVIDER and EMAIL_PROVIDER, and checks that the active providers have the settings they need.
/// </summary>
public static class ProviderSettings
{
    public const string Cloudinary = "cloudinary";
    public const string Local = "local";
    public const string S3 = "s3";
    public const string Mailgun = "mailgun";
    public const string Smtp = "smtp";
    public const string Log = "log";

    public static string StorageProvider => Normalise(Read("STORAGE_PROVIDER"), Cloudinary);

    public static string EmailProvider => Normalise(Read("EMAIL_PROVIDER"), Mailgun);

    public static void Validate() => Validate(Read);

    public static void Validate(Func<string, string?> read)
    {
        var storage = Normalise(read("STORAGE_PROVIDER"), Cloudinary);
        var email = Normalise(read("EMAIL_PROVIDER"), Mailgun);

        if (storage is not (Cloudinary or Local or S3))
            throw new InvalidOperationException(
                $"STORAGE_PROVIDER '{storage}' is not supported. Use cloudinary, local or s3.");

        if (email is not (Mailgun or Smtp or Log))
            throw new InvalidOperationException(
                $"EMAIL_PROVIDER '{email}' is not supported. Use mailgun, smtp or log.");

        var missing = new List<string>();

        switch (storage)
        {
            case Cloudinary:
                Require(read, missing, "CLOUDINARY_URL");
                break;
            case Local:
                Require(read, missing, "LOCAL_STORAGE_PATH");
                break;
            case S3:
                Require(read, missing, "S3_BUCKET");
                Require(read, missing, "S3_ACCESS_KEY");
                Require(read, missing, "S3_SECRET_KEY");
                break;
        }

        switch (email)
        {
            case Mailgun:
                Require(read, missing, "MAILGUN_DOMAIN");
                Require(read, missing, "MAILGUN_API_KEY");
                Require(read, missing, "SERVICE_EMAIL");
                break;
            case Smtp:
                Require(read, missing, "SMTP_HOST");
                Require(read, missing, "SERVICE_EMAIL");
                break;
            case Log:
                Require(read, missing, "SERVICE_EMAIL");
                break;
        }

        if (missing.Count > 0)
            throw new InvalidOperationException(
                $"The active providers need these settings: {string.Join(", ", missing)}.");

        if (storage == Local)
            EnsureLocalStorageIsWritable(read("LOCAL_STORAGE_PATH")!);

        if (email == Smtp)
            ValidateSmtpPort(read("SMTP_PORT"));
    }

    public static string LocalStoragePath =>
        Path.GetFullPath(Read("LOCAL_STORAGE_PATH") ??
                         throw new InvalidOperationException("LOCAL_STORAGE_PATH is not set."));

    public static string? Read(string name)
    {
        var value = Environment.GetEnvironmentVariable(name);
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }

    public static int SmtpPort
    {
        get
        {
            var value = Read("SMTP_PORT");
            return value == null ? 587 : int.Parse(value);
        }
    }

    public static bool SmtpUseSsl
    {
        get
        {
            var value = Read("SMTP_USE_SSL");
            if (value == null)
                return true;

            return value.Equals("true", StringComparison.OrdinalIgnoreCase) || value == "1";
        }
    }

    public static string S3Region => Read("S3_REGION") ?? "us-east-1";

    public static bool S3ForcePathStyle
    {
        get
        {
            var value = Read("S3_FORCE_PATH_STYLE");
            if (value != null)
                return value.Equals("true", StringComparison.OrdinalIgnoreCase) || value == "1";

            // Path-style addressing is the usual choice for MinIO and other S3-compatible stores.
            return Read("S3_SERVICE_URL") != null;
        }
    }

    private static string Normalise(string? value, string defaultValue) =>
        string.IsNullOrWhiteSpace(value) ? defaultValue : value.Trim().ToLowerInvariant();

    private static void Require(Func<string, string?> read, List<string> missing, string name)
    {
        if (string.IsNullOrWhiteSpace(read(name)))
            missing.Add(name);
    }

    private static void EnsureLocalStorageIsWritable(string path)
    {
        try
        {
            var fullPath = Path.GetFullPath(path);
            Directory.CreateDirectory(fullPath);
            var probe = Path.Combine(fullPath, $".facilityhub-write-test-{Guid.NewGuid():N}");
            File.WriteAllText(probe, "ok");
            File.Delete(probe);
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException($"LOCAL_STORAGE_PATH '{path}' is not writable.", ex);
        }
    }

    private static void ValidateSmtpPort(string? value)
    {
        if (value == null)
            return;

        if (!int.TryParse(value, out var port) || port is < 1 or > 65535)
            throw new InvalidOperationException("SMTP_PORT must be a number between 1 and 65535.");
    }
}
