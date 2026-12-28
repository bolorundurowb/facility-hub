using FacilityHub.Models.Service;
using FacilityHub.Services.Interfaces;
using MimeTypes;

namespace FacilityHub.Services.Implementations;

public class LocalFileStorageService : IMediaHandlerService
{
    private readonly ILogger<LocalFileStorageService> _logger;
    private readonly string _root;

    public LocalFileStorageService(ILogger<LocalFileStorageService> logger)
        : this(logger, ProviderSettings.LocalStoragePath)
    {
    }

    public LocalFileStorageService(ILogger<LocalFileStorageService> logger, string root)
    {
        _logger = logger;
        _root = Path.GetFullPath(root);
        Directory.CreateDirectory(_root);
    }

    public bool ServesThroughApplication => true;

    public async Task<IUploadResult?> UploadAsync(string fileName, Stream stream)
    {
        try
        {
            var id = Guid.NewGuid().ToString("N");
            var path = ResolvePath(id);
            if (path == null)
                return null;

            await using (var file = File.Create(path))
                await stream.CopyToAsync(file);

            var size = new FileInfo(path).Length;
            var format = Path.GetExtension(fileName).TrimStart('.');
            var mimeType = MimeTypeMap.GetMimeType(fileName);

            return new StoredFileResult(id, string.Empty, size, format, mimeType, fileName);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "File upload failed");
            return null;
        }
    }

    public Task DeleteAsync(string id)
    {
        var path = ResolvePath(id);
        if (path != null && File.Exists(path))
            File.Delete(path);

        return Task.CompletedTask;
    }

    public Task<Stream?> OpenReadAsync(string id)
    {
        var path = ResolvePath(id);
        if (path == null || !File.Exists(path))
            return Task.FromResult<Stream?>(null);

        return Task.FromResult<Stream?>(File.OpenRead(path));
    }

    private string? ResolvePath(string id)
    {
        if (!IsSafeId(id))
            return null;

        var path = Path.GetFullPath(Path.Combine(_root, id));
        var prefix = _root.TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
        if (!path.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            return null;

        return path;
    }

    private static bool IsSafeId(string id) =>
        id.Length > 0 && id.All(ch => char.IsAsciiLetterOrDigit(ch) || ch is '-' or '_');
}
