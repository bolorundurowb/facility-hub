using FacilityHub.Enums;
using FacilityHub.Models.Data;
using FacilityHub.Models.DTOs;
using FacilityHub.Models.Request;

namespace FacilityHub.Services.Interfaces;

public interface IFacilityService
{
    Task<PagedResult<Facility>> GetAll(Guid userId, FacilityListReq query);
    Task<List<FacilityPortfolioDto>> GetPortfolio(Guid userId);

    Task<Facility?> FindById(Guid userId, Guid facilityId);

    Task<bool> IsOwnerOrManager(Guid userId, Guid facilityId);

    Task<bool> IsOwner(Guid userId, Guid facilityId);

    Task<Facility> Create(User manager, string name, string address, LocationDto? location);

    Task<Facility> CreateUnit(Facility parent, CreateFacilityUnitReq req);
    Task<List<FacilityUnitDto>> GetUnits(Guid userId, Guid facilityId);
    Task<Facility> Update(Facility facility, string name, string address, LocationDto? location);

    Task Archive(Facility facility);

    Task<bool> RemoveManager(Facility facility, Guid managerId);

    Task<bool> RemoveOwner(Facility facility, Guid ownerId);

    Task<bool> DemoteOwner(Facility facility, Guid ownerId);

    Task<List<Document>> GetAllDocuments(Guid userId, Guid facilityId);

    Task<Document?> FindDocument(Guid userId, Guid facilityId, Guid documentId);

    Task<Document> AddDocument(Facility facility, User user, DocumentType documentType,
        IUploadResult details);

    Task<FacilityInvitation?> FindInvitationById(Guid invitationId);
    Task<List<FacilityInvitation>> GetInvitations(Guid userId, Guid facilityId);
    Task<FacilityInvitation?> FindManagedInvitation(Guid userId, Guid facilityId, Guid invitationId);
    Task ResendInvitation(FacilityInvitation invitation);
    Task RevokeInvitation(FacilityInvitation invitation);

    Task<(Tenant Tenant, FacilityInvitation? Invitation)> SetTenant(Facility facility, User inviter, User? user,
        string name, string emailAddress, string? phoneNumber, DateOnly startsAt, DateOnly endsAt, DateOnly paidAt);

    Task RenewTenancy(Facility facility, RenewTenancyReq request);

    Task SetRent(Facility facility, SetRentReq request);

    Task RecordRentPayment(Facility facility, RecordRentPaymentReq request);

    Task EndTenancy(Facility facility);

    Task<FacilityInvitation?> InviteContributor(Facility facility, User user, FacilityInvitationType invitationType,
        string emailAddress);

    Task ClaimInvitation(FacilityInvitation invitation, User user);
}
