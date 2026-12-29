namespace FacilityHub.Models.DTOs;

public record FacilityPortfolioDto(Guid Id, string Name, string Address, LocationDto? Location,
    int OpenIssueCount, bool CanEditLocation);
