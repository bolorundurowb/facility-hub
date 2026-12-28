using FacilityHub.Models.Email;
using FacilityHub.Services.Implementations;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace FacilityHub.UnitTests;

public class StorageAndEmailProviderTests
{
    [Fact]
    public async Task LocalStorageUploadsReadsAndDeletesAFile()
    {
        var root = Path.Combine(Path.GetTempPath(), $"facilityhub-storage-{Guid.NewGuid():N}");
        var storage = new LocalFileStorageService(NullLogger<LocalFileStorageService>.Instance, root);
        var content = "tenancy agreement"u8.ToArray();

        try
        {
            storage.ServesThroughApplication.Must().BeTrue();

            await using var upload = new MemoryStream(content);
            var result = await storage.UploadAsync("lease.pdf", upload);

            result.VerifyNullable().NotBeNull();
            result!.FileName.Must().Be("lease.pdf");
            result.Size.Must().Be(content.Length);
            result.MimeType.Must().Be("application/pdf");

            await using (var stored = await storage.OpenReadAsync(result.Id))
            {
                stored.VerifyNullable().NotBeNull();
                using var reader = new MemoryStream();
                stored!.CopyTo(reader);
                reader.ToArray().Must().BeSequenceEqual(content);
            }

            await storage.DeleteAsync(result.Id);
            (await storage.OpenReadAsync(result.Id)).VerifyNullable().BeNull();
        }
        finally
        {
            if (Directory.Exists(root))
                Directory.Delete(root, true);
        }
    }

    [Theory]
    [InlineData("../secret")]
    [InlineData("folder/file")]
    [InlineData("folder\\file")]
    public async Task LocalStorageIgnoresUnsafeFileIds(string id)
    {
        var root = Path.Combine(Path.GetTempPath(), $"facilityhub-storage-{Guid.NewGuid():N}");
        var storage = new LocalFileStorageService(NullLogger<LocalFileStorageService>.Instance, root);

        try
        {
            (await storage.OpenReadAsync(id)).VerifyNullable().BeNull();
            await storage.DeleteAsync(id);
        }
        finally
        {
            if (Directory.Exists(root))
                Directory.Delete(root, true);
        }
    }

    [Theory]
    [InlineData(null, typeof(CloudinaryService))]
    [InlineData("cloudinary", typeof(CloudinaryService))]
    [InlineData("LOCAL", typeof(LocalFileStorageService))]
    [InlineData("s3", typeof(S3StorageService))]
    public void StorageProviderSelectsTheMatchingService(string? provider, Type serviceType) =>
        ProviderSelector.StorageServiceType(provider).Must().Be(serviceType);

    [Theory]
    [InlineData(null, typeof(MailgunEmailService))]
    [InlineData("mailgun", typeof(MailgunEmailService))]
    [InlineData("SMTP", typeof(SmtpEmailService))]
    [InlineData("log", typeof(LogOnlyEmailService))]
    public void EmailProviderSelectsTheMatchingService(string? provider, Type serviceType) =>
        ProviderSelector.EmailServiceType(provider).Must().Be(serviceType);

    [Fact]
    public void CloudinaryKeepsServingFilesFromItsOwnUrls()
    {
        var storage = new CloudinaryService(NullLogger<CloudinaryService>.Instance);

        storage.ServesThroughApplication.Must().BeFalse();
    }

    [Fact]
    public async Task LogOnlyEmailRecordsTheMessageAndReportsSuccess()
    {
        var logger = new CapturingLogger<LogOnlyEmailService>();
        var service = new LogOnlyEmailService(logger);
        var message = new EmailMessage("Your password reset code", "<p>Reset</p>");

        var sent = await service.SendAsync(new EmailRecipient("ada@example.com", "Ada"), message);

        sent.Must().BeTrue();
        logger.Messages.Must().HaveCount(1);
        logger.Messages.Single().Must().Contain("ada@example.com");
        logger.Messages.Single().Must().Contain("Your password reset code");
        logger.Messages.Single().Must().Contain("<p>Reset</p>");
    }

    private sealed class CapturingLogger<T> : ILogger<T>
    {
        public List<string> Messages { get; } = [];

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
            Func<TState, Exception?, string> formatter) =>
            Messages.Add(formatter(state, exception));
    }
}
