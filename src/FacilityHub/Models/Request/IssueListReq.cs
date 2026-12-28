using FacilityHub.Enums;

namespace FacilityHub.Models.Request;

public class IssueListReq : PagedReq
{
    public string? Search { get; set; }

    public IssueStatus? Status { get; set; }

    public Guid? FacilityId { get; set; }

    public DateOnly? FiledFrom { get; set; }

    public DateOnly? FiledTo { get; set; }
}
