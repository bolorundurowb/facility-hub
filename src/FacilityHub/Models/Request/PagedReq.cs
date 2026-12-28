namespace FacilityHub.Models.Request;

public class PagedReq
{
    public const int DefaultPageSize = 10;

    public const int MaxPageSize = 100;

    public int Page { get; set; } = 1;

    public int PageSize { get; set; } = DefaultPageSize;
}
