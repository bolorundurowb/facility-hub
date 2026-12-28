using FacilityHub.Services.Implementations;
using FacilityHub.Services.Interfaces;

namespace FacilityHub;

public static class ProviderSelector
{
    public static Type StorageServiceType(string? provider = null) =>
        Normalise(provider ?? ProviderSettings.StorageProvider, ProviderSettings.Cloudinary) switch
        {
            ProviderSettings.Local => typeof(LocalFileStorageService),
            ProviderSettings.S3 => typeof(S3StorageService),
            ProviderSettings.Cloudinary => typeof(CloudinaryService),
            var unknown => throw new InvalidOperationException(
                $"STORAGE_PROVIDER '{unknown}' is not supported. Use cloudinary, local or s3.")
        };

    public static Type EmailServiceType(string? provider = null) =>
        Normalise(provider ?? ProviderSettings.EmailProvider, ProviderSettings.Mailgun) switch
        {
            ProviderSettings.Smtp => typeof(SmtpEmailService),
            ProviderSettings.Log => typeof(LogOnlyEmailService),
            ProviderSettings.Mailgun => typeof(MailgunEmailService),
            var unknown => throw new InvalidOperationException(
                $"EMAIL_PROVIDER '{unknown}' is not supported. Use mailgun, smtp or log.")
        };

    public static IMediaHandlerService CreateMediaHandler(ILoggerFactory loggerFactory) =>
        StorageServiceType() switch
        {
            var type when type == typeof(LocalFileStorageService) =>
                new LocalFileStorageService(loggerFactory.CreateLogger<LocalFileStorageService>()),
            var type when type == typeof(S3StorageService) =>
                new S3StorageService(loggerFactory.CreateLogger<S3StorageService>()),
            _ => new CloudinaryService(loggerFactory.CreateLogger<CloudinaryService>())
        };

    public static IEmailService CreateEmailService(ILoggerFactory loggerFactory) =>
        EmailServiceType() switch
        {
            var type when type == typeof(SmtpEmailService) =>
                new SmtpEmailService(loggerFactory.CreateLogger<SmtpEmailService>()),
            var type when type == typeof(LogOnlyEmailService) =>
                new LogOnlyEmailService(loggerFactory.CreateLogger<LogOnlyEmailService>()),
            _ => new MailgunEmailService(loggerFactory.CreateLogger<MailgunEmailService>())
        };

    private static string Normalise(string? value, string defaultValue) =>
        string.IsNullOrWhiteSpace(value) ? defaultValue : value.Trim().ToLowerInvariant();
}
