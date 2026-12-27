using System.Collections.Concurrent;
using FacilityHub.Models.Email;
using FacilityHub.Services.Interfaces;

namespace FacilityHub.IntegrationTests.Infrastructure;

public sealed class FakeEmailService : IEmailService
{
    private readonly ConcurrentQueue<(string Recipient, EmailMessage Message)> _sent = new();
    private readonly ConcurrentDictionary<string, byte> _throwOnSend = new();

    public void ThrowOnSendTo(string emailAddress) => _throwOnSend[emailAddress] = 0;

    public Task<bool> SendAsync(EmailRecipient recipient, EmailMessage emailMessage)
    {
        if (_throwOnSend.ContainsKey(recipient.Email))
            throw new InvalidOperationException($"Email send failed for {recipient.Email}.");

        _sent.Enqueue((recipient.Email, emailMessage));
        return Task.FromResult(true);
    }

    public List<EmailMessage> SentTo(string emailAddress) =>
        _sent.Where(x => x.Recipient == emailAddress).Select(x => x.Message).ToList();
}

public sealed class FakeMediaHandlerService : IMediaHandlerService
{
    public const string FileNameThatFailsToUpload = "upload-fails.pdf";

    private readonly ConcurrentDictionary<string, byte[]> _files = new();

    public bool ServesThroughApplication => true;

    public async Task<IUploadResult?> UploadAsync(string fileName, Stream stream)
    {
        if (fileName == FileNameThatFailsToUpload)
            return null;

        using var content = new MemoryStream();
        await stream.CopyToAsync(content);

        var id = Guid.NewGuid().ToString("N");
        _files[id] = content.ToArray();
        return new UploadResult(id, $"https://files.test/{id}", content.Length, "pdf", "application/pdf", fileName);
    }

    public Task DeleteAsync(string id)
    {
        _files.TryRemove(id, out _);
        return Task.CompletedTask;
    }

    public Task<Stream?> OpenReadAsync(string id)
    {
        if (!_files.TryGetValue(id, out var content))
            return Task.FromResult<Stream?>(null);

        return Task.FromResult<Stream?>(new MemoryStream(content));
    }

    public byte[]? Find(string id) => _files.GetValueOrDefault(id);

    private sealed record UploadResult(string Id, string Url, long Size, string Format, string MimeType,
        string FileName) : IUploadResult;
}
