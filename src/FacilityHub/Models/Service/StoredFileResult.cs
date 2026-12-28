using FacilityHub.Services.Interfaces;

namespace FacilityHub.Models.Service;

public record StoredFileResult(
    string Id,
    string Url,
    long Size,
    string Format,
    string MimeType,
    string FileName) : IUploadResult;
