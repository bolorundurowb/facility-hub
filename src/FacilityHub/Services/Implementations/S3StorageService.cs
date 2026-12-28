using Amazon;
using Amazon.Runtime;
using Amazon.S3;
using Amazon.S3.Model;
using FacilityHub.Models.Service;
using FacilityHub.Services.Interfaces;
using MimeTypes;

namespace FacilityHub.Services.Implementations;

public class S3StorageService : IMediaHandlerService, IDisposable
{
    private readonly ILogger<S3StorageService> _logger;
    private readonly IAmazonS3 _client;
    private readonly string _bucket;

    public S3StorageService(ILogger<S3StorageService> logger)
    {
        _logger = logger;
        _bucket = ProviderSettings.Read("S3_BUCKET")!;
        _client = CreateClient();
    }

    public S3StorageService(ILogger<S3StorageService> logger, IAmazonS3 client, string bucket)
    {
        _logger = logger;
        _client = client;
        _bucket = bucket;
    }

    public bool ServesThroughApplication => true;

    public async Task<IUploadResult?> UploadAsync(string fileName, Stream stream)
    {
        try
        {
            var id = Guid.NewGuid().ToString("N");
            var mimeType = MimeTypeMap.GetMimeType(fileName);
            var size = stream.CanSeek ? stream.Length - stream.Position : 0;

            if (!stream.CanSeek)
            {
                var buffer = new MemoryStream();
                await stream.CopyToAsync(buffer);
                buffer.Position = 0;
                stream = buffer;
                size = buffer.Length;
            }

            var request = new PutObjectRequest
            {
                BucketName = _bucket,
                Key = Key(id),
                InputStream = stream,
                ContentType = mimeType,
                AutoCloseStream = false
            };

            await _client.PutObjectAsync(request);

            var format = Path.GetExtension(fileName).TrimStart('.');
            return new StoredFileResult(id, string.Empty, size, format, mimeType, fileName);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "File upload failed");
            return null;
        }
    }

    public async Task DeleteAsync(string id)
    {
        if (!IsSafeId(id))
            return;

        await _client.DeleteObjectAsync(_bucket, Key(id));
    }

    public async Task<Stream?> OpenReadAsync(string id)
    {
        if (!IsSafeId(id))
            return null;

        try
        {
            using var response = await _client.GetObjectAsync(_bucket, Key(id));
            var memory = new MemoryStream();
            await response.ResponseStream.CopyToAsync(memory);
            memory.Position = 0;
            return memory;
        }
        catch (AmazonS3Exception ex) when (ex.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            return null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "File download failed");
            return null;
        }
    }

    public void Dispose() => _client.Dispose();

    private static IAmazonS3 CreateClient()
    {
        var accessKey = ProviderSettings.Read("S3_ACCESS_KEY")!;
        var secretKey = ProviderSettings.Read("S3_SECRET_KEY")!;
        var region = ProviderSettings.S3Region;
        var serviceUrl = ProviderSettings.Read("S3_SERVICE_URL");

        var config = new AmazonS3Config
        {
            ForcePathStyle = ProviderSettings.S3ForcePathStyle
        };

        if (serviceUrl != null)
        {
            config.ServiceURL = serviceUrl;
            config.AuthenticationRegion = region;
        }
        else
        {
            config.RegionEndpoint = RegionEndpoint.GetBySystemName(region);
        }

        return new AmazonS3Client(new BasicAWSCredentials(accessKey, secretKey), config);
    }

    private static string Key(string id) => $"FacilityHub/{id}";

    private static bool IsSafeId(string id) =>
        id.Length > 0 && id.All(ch => char.IsAsciiLetterOrDigit(ch) || ch is '-' or '_');
}
