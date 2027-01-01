namespace FacilityHub.Models.Request;

public record ContractorReq(string Name, string PhoneNumber, string? EmailAddress, string Trade, string? Notes);
