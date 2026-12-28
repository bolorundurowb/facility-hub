namespace FacilityHub.Models.Response;

public record PagedRes<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount);
