namespace FacilityHub.Extensions;

public static class FormFileExtensions
{
    public static bool HasAcceptedExtension(this IFormFile? file, IEnumerable<string> acceptedExtensions) =>
        acceptedExtensions.Contains(Path.GetExtension(file?.FileName), StringComparer.OrdinalIgnoreCase);
}
