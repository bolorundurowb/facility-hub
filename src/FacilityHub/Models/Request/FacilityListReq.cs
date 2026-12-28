using FacilityHub.Enums;

namespace FacilityHub.Models.Request;

public class FacilityListReq : PagedReq
{
    public string? Search { get; set; }

    public FacilityRole? Role { get; set; }
}
