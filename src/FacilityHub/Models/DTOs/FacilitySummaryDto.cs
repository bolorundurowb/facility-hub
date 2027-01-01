namespace FacilityHub.Models.DTOs;

public record FacilitySummaryDto(Guid Id, string Name, string Address, LocationDto? Location, Guid? ParentId = null, bool IsBuilding = false);
