namespace FacilityHub.Extensions;

public static class SearchPattern
{
    /// <summary>Builds a case-insensitive contains pattern and treats LIKE wildcards as literal characters.</summary>
    public static string Contains(string search)
    {
        var escaped = search.Trim()
            .Replace("\\", "\\\\", StringComparison.Ordinal)
            .Replace("%", "\\%", StringComparison.Ordinal)
            .Replace("_", "\\_", StringComparison.Ordinal);

        return $"%{escaped}%";
    }
}
