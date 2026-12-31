using FacilityHub.DataContext;
using FacilityHub.Enums;
using FacilityHub.Extensions;
using FacilityHub.Models.Data;
using FacilityHub.Models.DTOs;
using FacilityHub.Models.Request;
using FacilityHub.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace FacilityHub.Services.Implementations;

public class FacilityService(FacilityHubDbContext dbContext, IMediaHandlerService mediaHandlerService) : IFacilityService
{
    public async Task<PagedResult<Facility>> GetAll(Guid userId, FacilityListReq query)
    {
        var facilities = GetVisibleFacilities(userId);

        facilities = query.Role switch
        {
            FacilityRole.Rented => facilities.Where(x => x.Tenant!.User!.Id == userId),
            FacilityRole.Owned => facilities.OwnedBy(userId),
            FacilityRole.Managed => facilities.ManagedBy(userId),
            _ => facilities
        };

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var pattern = SearchPattern.Contains(query.Search);
            facilities = facilities.Where(x =>
                EF.Functions.ILike(x.Name, pattern, "\\")
                || EF.Functions.ILike(x.Address, pattern, "\\"));
        }

        var totalCount = await facilities.CountAsync();
        var items = await facilities
            .OrderBy(x => x.Name)
            .ThenBy(x => x.Id)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync();

        return new PagedResult<Facility>(items, totalCount);
    }

    public Task<List<FacilityPortfolioDto>> GetPortfolio(Guid userId)
    {
        var visibleIssues = dbContext.Issues.VisibleTo(userId)
            .Where(x => x.Status != IssueStatus.Closed && x.Status != IssueStatus.Duplicate);

        return GetVisibleFacilities(userId)
            .OrderBy(x => x.Name)
            .ThenBy(x => x.Id)
            .Select(x => new FacilityPortfolioDto(
                x.Id,
                x.Name,
                x.Address,
                x.Location == null ? null : new LocationDto
                {
                    Longitude = x.Location.X,
                    Latitude = x.Location.Y
                },
                visibleIssues.Count(issue => issue.Facility.Id == x.Id || (issue.Facility.ParentId == x.Id && !issue.Facility.IsArchived)),
                (x.Owners.Any(y => y.Id == userId) || x.Managers.Any(y => y.Id == userId) || x.Parent != null && (x.Parent.Owners.Any(y => y.Id == userId) || x.Parent.Managers.Any(y => y.Id == userId)))))
            .ToListAsync();
    }

    private IQueryable<Facility> GetVisibleFacilities(Guid userId) => dbContext.Facilities
        .AsNoTracking()
        .Where(x => !x.IsArchived)
        .VisibleTo(userId);

    public Task<Facility?> FindById(Guid userId, Guid facilityId) =>
        dbContext.Facilities
            .VisibleTo(userId)
            .Include(x => x.Tenant).ThenInclude(x => x!.User)
            .Include(x => x.PreviousTenants).ThenInclude(x => x.User)
            .Include(x => x.Managers)
            .Include(x => x.Owners)
            .Include(x => x.Parent).ThenInclude(x => x!.Owners)
            .Include(x => x.Parent).ThenInclude(x => x!.Managers)
            .FirstOrDefaultAsync(x => x.Id == facilityId);

    public Task<bool> IsOwnerOrManager(Guid userId, Guid facilityId) =>
        dbContext.Facilities.AdministeredBy(userId).AnyAsync(x => x.Id == facilityId);

    public Task<bool> IsOwner(Guid userId, Guid facilityId) =>
        dbContext.Facilities.OwnedBy(userId).AnyAsync(x => x.Id == facilityId);

    public async Task<Facility> CreateUnit(Facility parent, CreateFacilityUnitReq req)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync();
        await LockFacility(parent);
        var unit = parent.AddUnit(req.Name.Trim(), req.Address, req.Location);
        dbContext.Facilities.Add(unit);
        await dbContext.SaveChangesAsync();
        await transaction.CommitAsync();
        return unit;
    }

    public Task<List<FacilityUnitDto>> GetUnits(Guid userId, Guid facilityId) =>
        dbContext.Facilities.AsNoTracking()
            .Where(x => x.ParentId == facilityId &&
                (x.Parent!.Owners.Any(u => u.Id == userId) || x.Parent.Managers.Any(u => u.Id == userId)))
            .OrderBy(x => x.Name).ThenBy(x => x.Id)
            .Select(x => new FacilityUnitDto(x.Id, x.Name, x.IsArchived, x.Tenant != null,
                x.Issues.Count(i => i.Status != IssueStatus.Closed && i.Status != IssueStatus.Duplicate)))
            .ToListAsync();

    public async Task<Facility> Create(User manager, string name, string address, LocationDto? location)
    {
        var facility = new Facility(name, manager, address, location);
        await dbContext.Facilities.AddAsync(facility);
        await dbContext.SaveChangesAsync();

        return facility;
    }

    public async Task<Facility> Update(Facility facility, string name, string address, LocationDto? location)
    {
        facility.UpdateDetails(name, address, location);
        await dbContext.SaveChangesAsync();

        return facility;
    }

    public async Task Archive(Facility facility)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync();
        await LockFacility(facility);
        if (await dbContext.Facilities.AnyAsync(x => x.ParentId == facility.Id && !x.IsArchived))
            throw new InvalidOperationException("Archive all units before archiving the building.");
        facility.Archive();
        await dbContext.SaveChangesAsync();
        await transaction.CommitAsync();
    }

    private async Task LockFacility(Facility facility)
    {
        // Unit creation and archiving must agree about whether the building has active units.
        await dbContext.Database.ExecuteSqlInterpolatedAsync($"""SELECT 1 FROM "Facilities" WHERE "Id" = {facility.Id} FOR UPDATE""");
        await dbContext.Entry(facility).ReloadAsync();
    }

    public async Task<bool> RemoveManager(Facility facility, Guid managerId)
    {
        await LoadPeople(facility);

        if (!facility.RemoveManager(managerId))
            return false;

        await dbContext.SaveChangesAsync();
        return true;
    }

    public async Task<bool> RemoveOwner(Facility facility, Guid ownerId)
    {
        await LoadPeople(facility);

        if (!facility.RemoveOwner(ownerId))
            return false;

        await dbContext.SaveChangesAsync();
        return true;
    }

    public async Task<bool> DemoteOwner(Facility facility, Guid ownerId)
    {
        await LoadPeople(facility);

        if (!facility.DemoteOwner(ownerId))
            return false;

        await dbContext.SaveChangesAsync();
        return true;
    }

    public Task<List<Document>> GetAllDocuments(Guid userId, Guid facilityId)
    {
        return dbContext.Facilities
            .Where(x => x.Id == facilityId)
            .AdministeredBy(userId)
            .SelectMany(x => x.Documents)
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync();
    }

    public Task<Document?> FindDocument(Guid userId, Guid facilityId, Guid documentId)
    {
        return dbContext.Facilities
            .Where(x => x.Id == facilityId)
            .AdministeredBy(userId)
            .SelectMany(x => x.Documents)
            .FirstOrDefaultAsync(x => x.Id == documentId);
    }

    public async Task<Document> AddDocument(Facility facility, User user, DocumentType documentType,
        IUploadResult details)
    {
        var document = new Document(
            details.FileName,
            documentType,
            details.Size,
            details.Id,
            details.Url,
            details.MimeType,
            user
        );
        facility.AddDocument(document);
        await dbContext.SaveChangesAsync();

        if (mediaHandlerService.ServesThroughApplication)
        {
            document.SetUrl($"/api/facilities/{facility.Id}/documents/{document.Id}/content");
            await dbContext.SaveChangesAsync();
        }

        return document;
    }

    private IQueryable<FacilityInvitation> ManagedInvitations(Guid userId, Guid facilityId) =>
        dbContext.FacilityInvitations
            .Where(x => x.Facility.Id == facilityId &&
                (x.Facility.Owners.Any(u => u.Id == userId) || x.Facility.Managers.Any(u => u.Id == userId)
                 || x.Facility.Parent != null && (x.Facility.Parent.Owners.Any(u => u.Id == userId)
                     || x.Facility.Parent.Managers.Any(u => u.Id == userId))))
            .Include(x => x.Facility)
            .Include(x => x.InvitedBy);

    public Task<List<FacilityInvitation>> GetInvitations(Guid userId, Guid facilityId) =>
        ManagedInvitations(userId, facilityId).OrderByDescending(x => x.InvitedAt).ToListAsync();

    public Task<FacilityInvitation?> FindManagedInvitation(Guid userId, Guid facilityId, Guid invitationId) =>
        ManagedInvitations(userId, facilityId).FirstOrDefaultAsync(x => x.Id == invitationId);

    public async Task ResendInvitation(FacilityInvitation invitation)
    {
        invitation.GenerateClaimDetails();
        await dbContext.SaveChangesAsync();
    }

    public async Task RevokeInvitation(FacilityInvitation invitation)
    {
        invitation.Revoke();
        await dbContext.SaveChangesAsync();
    }

    public Task<FacilityInvitation?> FindInvitationById(Guid invitationId)
    {
        return dbContext.FacilityInvitations
            .Include(x => x.Facility)
            .Include(x => x.Facility.Tenant)
            .FirstOrDefaultAsync(x => x.Id == invitationId);
    }

    public async Task<(Tenant Tenant, FacilityInvitation? Invitation)> SetTenant(Facility facility, User inviter,
        User? user, string name, string emailAddress, string? phoneNumber, DateOnly startsAt, DateOnly endsAt,
        DateOnly paidAt)
    {
        await ExpireOutstandingTenantInvitations(facility.Id);

        var tenant = facility.SetTenant(inviter, user, name, emailAddress, phoneNumber, startsAt, endsAt, paidAt);
        await dbContext.SaveChangesAsync();

        // if the tenant doesn't have a user account, invite them
        FacilityInvitation? invitation = null;
        if (user == null)
            invitation = await InviteContributor(facility, inviter, FacilityInvitationType.FacilityTenant, emailAddress);

        return (tenant, invitation);
    }

    public async Task RenewTenancy(Facility facility, RenewTenancyReq request)
    {
        facility.Tenant!.Renew(request.StartsAt, request.EndsAt);
        await SaveTenancyHistory(facility.Tenant);
    }

    public async Task SetRent(Facility facility, SetRentReq request)
    {
        facility.Tenant!.SetRent(request.Amount, request.Currency, request.DuePattern);
        await SaveTenancyHistory(facility.Tenant);
    }

    public async Task RecordRentPayment(Facility facility, RecordRentPaymentReq request)
    {
        facility.Tenant!.RecordPayment(request.Date, request.Amount);
        await SaveTenancyHistory(facility.Tenant);
    }

    public async Task EndTenancy(Facility facility)
    {
        facility.EndTenancy();
        await ExpireOutstandingTenantInvitations(facility.Id);
        await dbContext.SaveChangesAsync();
    }

    private async Task SaveTenancyHistory(Tenant tenant)
    {
        // The dynamic JSON mapping does not track mutations to individual periods.
        dbContext.Entry(tenant).Property(x => x.History).IsModified = true;
        await dbContext.SaveChangesAsync();
    }

    public async Task<FacilityInvitation?> InviteContributor(Facility facility, User user,
        FacilityInvitationType invitationType, string emailAddress)
    {
        var normalizedEmailAddress = emailAddress.Trim().ToLowerInvariant();
        var invitation = await dbContext.FacilityInvitations
            .FirstOrDefaultAsync(x =>
                x.Facility.Id == facility.Id
                && x.EmailAddress == normalizedEmailAddress
                && x.Type == invitationType
                && !x.IsRevoked
            );

        if (invitation == null)
        {
            invitation = new FacilityInvitation(facility, user, invitationType, normalizedEmailAddress);
            await dbContext.FacilityInvitations.AddAsync(invitation);
        }
        else if (invitation.IsClaimed)
        {
            return null;
        }
        else
        {
            invitation.GenerateClaimDetails();
        }

        await dbContext.SaveChangesAsync();
        return invitation;
    }

    public async Task ClaimInvitation(FacilityInvitation invitation, User user)
    {
        if (!user.EmailAddress.EmailEquals(invitation.EmailAddress))
            throw new InvalidOperationException("The invitation was sent to a different email address.");

        invitation.Claim();

        var facility = invitation.Facility;
        if (invitation.Type == FacilityInvitationType.FacilityTenant)
        {
            await dbContext.Entry(facility)
                .Reference(x => x.Tenant)
                .LoadAsync();

            if (facility.Tenant == null)
                throw new ArgumentNullException(nameof(facility.Tenant), "No tenant set on facility to be claimed");

            if (!facility.Tenant.EmailAddress.EmailEquals(invitation.EmailAddress))
                throw new InvalidOperationException("The invitation is not for the facility's current tenant.");

            // update the user details if not set
            var tenant = facility.Tenant;
            var (firstName, lastName) = tenant.Name.SplitName();

            if (string.IsNullOrWhiteSpace(user.FirstName))
                user.UpdateFirstName(firstName);

            if (string.IsNullOrWhiteSpace(user.LastName))
                user.UpdateLastName(lastName);

            if (string.IsNullOrWhiteSpace(user.PhoneNumber))
                user.UpdatePhoneNumber(tenant.PhoneNumber);

            facility.Tenant!.SetUser(user);
        }
        else
        {
            await dbContext.Entry(facility)
                .Collection(x => x.Managers)
                .LoadAsync();
            await dbContext.Entry(facility)
                .Collection(x => x.Owners)
                .LoadAsync();

            if (invitation.Type == FacilityInvitationType.FacilityManager)
                facility.AddManager(user);
            else if (invitation.Type == FacilityInvitationType.FacilityOwner)
                facility.AddOwner(user);
        }

        await dbContext.SaveChangesAsync();
    }

    private async Task LoadPeople(Facility facility)
    {
        await dbContext.Entry(facility).Collection(x => x.Managers).LoadAsync();
        await dbContext.Entry(facility).Collection(x => x.Owners).LoadAsync();
    }

    private async Task ExpireOutstandingTenantInvitations(Guid facilityId)
    {
        var invitations = await dbContext.FacilityInvitations
            .Where(x =>
                x.Facility.Id == facilityId
                && x.Type == FacilityInvitationType.FacilityTenant
                && !x.IsClaimed
                && !x.IsRevoked
            )
            .ToListAsync();

        foreach (var invitation in invitations)
            invitation.Expire();
    }
}
