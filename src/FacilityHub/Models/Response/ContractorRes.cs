namespace FacilityHub.Models.Response;

public record ContractorRes(Guid Id, string Name, string PhoneNumber, string? EmailAddress,
    string Trade, string? Notes, bool Archived);
