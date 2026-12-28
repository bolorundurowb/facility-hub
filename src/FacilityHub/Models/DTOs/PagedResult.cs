namespace FacilityHub.Models.DTOs;

public record PagedResult<T>(List<T> Items, int TotalCount);
