using FacilityHub.Models.DTOs;

namespace FacilityHub.Models.Response;

public class FacilityRes
{
    public Guid Id { get; set; }

    public string Name { get; set; } = null!;

    public string Address { get; set; } = null!;

    public TenantRes? Tenant { get; set; }

    public List<TenantRes>? PreviousTenancies { get; set; }

    public LocationDto? Location { get; set; }

    public bool IsTenant { get; set; }

    public bool IsOwner { get; set; }

    public bool IsManager { get; set; }

    public bool IsArchived { get; set; }

    public List<UserRes> Owners { get; set; } = [];

    public List<UserRes> Managers { get; set; } = [];
}
