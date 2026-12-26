using FacilityHub.Enums;
using FacilityHub.Models.Data;
using FacilityHub.Models.DTOs;
using FacilityHub.Models.Request;

namespace FacilityHub.Services.Interfaces;

public interface IFacilityService
{
    Task<PagedResult<Facility>> GetAll(Guid userId, FacilityListReq query);

    Task<Facility?> FindById(Guid userId, Guid facilityId);

    Task<bool> IsOwnerOrManager(Guid userId, Guid facilityId);

    Task<Facility> Create(User manager, string name, string address, LocationDto? location);

    Task<List<Document>> GetAllDocuments(Guid userId, Guid facilityId);

    Task<Document?> FindDocument(Guid userId, Guid facilityId, Guid documentId);

    Task<Document> AddDocument(Facility facility, User user, DocumentType documentType,
        IUploadResult details);

    Task<FacilityInvitation?> FindInvitationById(Guid invitationId);

    Task<(Tenant Tenant, FacilityInvitation? Invitation)> SetTenant(Facility facility, User inviter, User? user,
        string name, string emailAddress, string? phoneNumber, DateOnly startsAt, DateOnly endsAt, DateOnly paidAt);

    Task<FacilityInvitation?> InviteContributor(Facility facility, User user, FacilityInvitationType invitationType,
        string emailAddress);

    Task ClaimInvitation(FacilityInvitation invitation, User user);
}
