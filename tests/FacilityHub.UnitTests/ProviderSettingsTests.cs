namespace FacilityHub.UnitTests;

public class ProviderSettingsTests
{
    [Fact]
    public void MissingProviderNamesUseCloudinaryAndMailgun()
    {
        var values = DefaultCloudinaryAndMailgun();

        ProviderSettings.Validate(Name => values.GetValueOrDefault(Name));
    }

    [Theory]
    [InlineData("CLOUDINARY")]
    [InlineData(" cloudinary ")]
    public void ProviderNamesIgnoreCaseAndSurroundingSpaces(string storageProvider)
    {
        var values = DefaultCloudinaryAndMailgun();
        values["STORAGE_PROVIDER"] = storageProvider;

        ProviderSettings.Validate(Name => values.GetValueOrDefault(Name));
    }

    [Fact]
    public void UnknownStorageProviderFailsWithAClearMessage()
    {
        var values = DefaultCloudinaryAndMailgun();
        values["STORAGE_PROVIDER"] = "azure";

        var message = ValidationMessage(values);

        message.Must().Contain("STORAGE_PROVIDER");
        message.Must().Contain("cloudinary, local or s3");
    }

    [Fact]
    public void UnknownEmailProviderFailsWithAClearMessage()
    {
        var values = DefaultCloudinaryAndMailgun();
        values["EMAIL_PROVIDER"] = "sendgrid";

        var message = ValidationMessage(values);

        message.Must().Contain("EMAIL_PROVIDER");
        message.Must().Contain("mailgun, smtp or log");
    }

    [Fact]
    public void CloudinaryRequiresItsUrlAndIgnoresLocalAndS3Settings()
    {
        var values = DefaultCloudinaryAndMailgun();
        values.Remove("CLOUDINARY_URL");
        values["LOCAL_STORAGE_PATH"] = "";
        values["S3_BUCKET"] = "";

        var message = ValidationMessage(values);

        message.Must().Contain("CLOUDINARY_URL");
        message.Must().NotContain("LOCAL_STORAGE_PATH");
        message.Must().NotContain("S3_BUCKET");
    }

    [Fact]
    public void LocalStorageRequiresAWritablePathAndIgnoresCloudinary()
    {
        var path = Path.Combine(Path.GetTempPath(), $"facilityhub-storage-{Guid.NewGuid():N}");
        var values = DefaultCloudinaryAndMailgun();
        values["STORAGE_PROVIDER"] = "local";
        values.Remove("CLOUDINARY_URL");
        values["LOCAL_STORAGE_PATH"] = path;

        try
        {
            ProviderSettings.Validate(Name => values.GetValueOrDefault(Name));
            Directory.Exists(path).Must().BeTrue();
        }
        finally
        {
            if (Directory.Exists(path))
                Directory.Delete(path, true);
        }
    }

    [Fact]
    public void LocalStorageFailsWhenThePathIsMissing()
    {
        var values = DefaultCloudinaryAndMailgun();
        values["STORAGE_PROVIDER"] = "local";
        values.Remove("CLOUDINARY_URL");

        var message = ValidationMessage(values);

        message.Must().Contain("LOCAL_STORAGE_PATH");
        message.Must().NotContain("CLOUDINARY_URL");
    }

    [Fact]
    public void S3RequiresBucketAndKeysAndIgnoresCloudinary()
    {
        var values = DefaultCloudinaryAndMailgun();
        values["STORAGE_PROVIDER"] = "s3";
        values.Remove("CLOUDINARY_URL");
        values["S3_BUCKET"] = "facility-hub";
        values["S3_ACCESS_KEY"] = "key";
        values["S3_SECRET_KEY"] = "secret";

        ProviderSettings.Validate(Name => values.GetValueOrDefault(Name));

        values.Remove("S3_SECRET_KEY");
        var message = ValidationMessage(values);

        message.Must().Contain("S3_SECRET_KEY");
        message.Must().NotContain("CLOUDINARY_URL");
    }

    [Fact]
    public void MailgunRequiresDomainAndApiKey()
    {
        var values = DefaultCloudinaryAndMailgun();
        values.Remove("MAILGUN_API_KEY");

        ValidationMessage(values).Must().Contain("MAILGUN_API_KEY");
    }

    [Fact]
    public void SmtpRequiresHostAndSenderAndIgnoresMailgun()
    {
        var values = DefaultCloudinaryAndMailgun();
        values["EMAIL_PROVIDER"] = "smtp";
        values.Remove("MAILGUN_DOMAIN");
        values.Remove("MAILGUN_API_KEY");
        values["SMTP_HOST"] = "localhost";
        values["SERVICE_EMAIL"] = "no-reply@example.com";

        ProviderSettings.Validate(Name => values.GetValueOrDefault(Name));

        values.Remove("SMTP_HOST");
        var message = ValidationMessage(values);

        message.Must().Contain("SMTP_HOST");
        message.Must().NotContain("MAILGUN_DOMAIN");
    }

    [Fact]
    public void SmtpRejectsAnInvalidPort()
    {
        var values = DefaultCloudinaryAndMailgun();
        values["EMAIL_PROVIDER"] = "smtp";
        values["SMTP_HOST"] = "localhost";
        values["SERVICE_EMAIL"] = "no-reply@example.com";
        values["SMTP_PORT"] = "70000";

        ValidationMessage(values).Must().Contain("SMTP_PORT");
    }

    [Fact]
    public void LogOnlyEmailDoesNotRequireMailgunOrSmtp()
    {
        var values = DefaultCloudinaryAndMailgun();
        values["EMAIL_PROVIDER"] = "log";
        values.Remove("MAILGUN_DOMAIN");
        values.Remove("MAILGUN_API_KEY");
        values["SERVICE_EMAIL"] = "no-reply@example.com";

        ProviderSettings.Validate(Name => values.GetValueOrDefault(Name));
    }

    private static string ValidationMessage(Dictionary<string, string> values)
    {
        try
        {
            ProviderSettings.Validate(Name => values.GetValueOrDefault(Name));
        }
        catch (InvalidOperationException ex)
        {
            return ex.Message;
        }

        Ensure.Fail("Expected provider validation to fail.");
        return string.Empty;
    }

    private static Dictionary<string, string> DefaultCloudinaryAndMailgun() => new()
    {
        ["CLOUDINARY_URL"] = "cloudinary://key:secret@cloud",
        ["MAILGUN_DOMAIN"] = "mg.example.com",
        ["MAILGUN_API_KEY"] = "not-a-real-key",
        ["SERVICE_EMAIL"] = "no-reply@example.com"
    };
}
