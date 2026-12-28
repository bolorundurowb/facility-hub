namespace FacilityHub.Services.Interfaces;

public interface IMediaHandlerService
{
    /// <summary>
    /// True when files must be downloaded through the application so that facility and issue access rules apply.
    /// </summary>
    bool ServesThroughApplication { get; }

    Task<IUploadResult?> UploadAsync(string fileName, Stream stream);

    Task DeleteAsync(string id);

    Task<Stream?> OpenReadAsync(string id);
}
