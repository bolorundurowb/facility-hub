using CloudinaryDotNet;
using CloudinaryDotNet.Actions;
using dotenv.net.Utilities;
using FacilityHub.Models.Service;
using FacilityHub.Services.Interfaces;
using MimeTypes;

namespace FacilityHub.Services.Implementations;

public class CloudinaryService : IMediaHandlerService
{
    private ILogger<CloudinaryService> _logger;
    private readonly Cloudinary? _cloudinary;

    public CloudinaryService(ILogger<CloudinaryService> logger)
    {
        EnvReader.TryGetStringValue("CLOUDINARY_URL", out var cloudinaryUrl);

        _logger = logger;
        // Controllers that list facilities or issues also depend on this service, so a missing
        // Cloudinary account must not prevent those requests from being constructed.
        _cloudinary = string.IsNullOrWhiteSpace(cloudinaryUrl) ? null : new Cloudinary(cloudinaryUrl);
    }

    public bool ServesThroughApplication => false;

    public async Task<IUploadResult?> UploadAsync(string fileName, Stream stream)
    {
        if (_cloudinary is null)
        {
            _logger.LogError("Image upload failed because CLOUDINARY_URL is not configured");
            return null;
        }

        try
        {
            var mimeType = MimeTypeMap.GetMimeType(fileName);
            var uploadParams = new ImageUploadParams
            {
                Folder = "FacilityHub",
                File = new FileDescription(fileName, stream),
            };

            var uploadResult = await _cloudinary.UploadAsync(uploadParams);
            return new CloudinaryResult(mimeType, uploadResult);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Image upload failed");
            return null;
        }
    }

    public async Task DeleteAsync(string id)
    {
        if (_cloudinary is null)
        {
            _logger.LogError("Image delete failed because CLOUDINARY_URL is not configured");
            return;
        }

        var deleteParam = new DeletionParams(id);
        await _cloudinary.DestroyAsync(deleteParam);
    }

    public async Task<Stream?> OpenReadAsync(string id)
    {
        try
        {
            var url = _cloudinary.Api.Url.Secure().BuildUrl(id);
            using var httpClient = new HttpClient();
            using var response = await httpClient.GetAsync(url);
            if (!response.IsSuccessStatusCode)
                return null;

            var memory = new MemoryStream();
            await response.Content.CopyToAsync(memory);
            memory.Position = 0;
            return memory;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "File download failed");
            return null;
        }
    }
}
