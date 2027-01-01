namespace FacilityHub.Models.DTOs;

public record FacilityUnitDto(Guid Id, string Name, bool IsArchived, bool IsOccupied, int OpenIssueCount);
