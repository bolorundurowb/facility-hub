using FacilityHub.Models.DTOs;

namespace FacilityHub.Models.Request;

public record CreateFacilityUnitReq(string Name, string? Address, LocationDto? Location);
