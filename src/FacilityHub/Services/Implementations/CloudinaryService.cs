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
    private readonly Cloudinary _cloudinary;

    public CloudinaryService(ILogger<CloudinaryService> logger)
    {
        EnvReader.TryGetStringValue("CLOUDINARY_URL", out var cloudinaryUrl);

        _logger = logger;
        _cloudinary = new Cloudinary(cloudinaryUrl);
    }

    public bool ServesThroughApplication => false;

    public async Task<IUploadResult?> UploadAsync(string fileName, Stream stream)
    {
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
