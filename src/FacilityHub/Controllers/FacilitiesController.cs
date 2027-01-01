using FacilityHub.Extensions;
using FacilityHub.Models.Data;
using FacilityHub.Models.DTOs;
using FacilityHub.Models.Request;
using FacilityHub.Models.Response;
using FacilityHub.Services.Interfaces;
using MapsterMapper;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FacilityHub.Controllers;

public class FacilitiesController(
    IMapper mapper,
    IFacilityService facilityService,
    IUserService userService,
    IMediaHandlerService mediaService,
    IIssueService issueService,
    IDocumentService documentService)
    : ApiController(mapper)
{
    [HttpGet("")]
    [ProducesResponseType(typeof(PagedRes<FacilitySummaryDto>), 200)]
    public async Task<IActionResult> GetAll([FromQuery] FacilityListReq req)
    {
        var userId = User.GetCallerId();
        var facilities = await facilityService.GetAll(userId, req);

        return Ok(new PagedRes<FacilitySummaryDto>(
            Mapper.Map<List<FacilitySummaryDto>>(facilities.Items),
            req.Page,
            req.PageSize,
            facilities.TotalCount));
    }

    [HttpGet("portfolio")]
    [ProducesResponseType(typeof(List<FacilityPortfolioDto>), 200)]
    public async Task<IActionResult> GetPortfolio()
    {
        var userId = User.GetCallerId();
        return Ok(await facilityService.GetPortfolio(userId));
    }

    [HttpPost("")]
    [ProducesResponseType(typeof(FacilityRes), 201)]
    [ProducesResponseType(typeof(GenericRes), 403)]
    public async Task<IActionResult> Create([FromBody] CreateFacilityReq req)
    {
        var userId = User.GetCallerId();
        var user = await userService.FindById(userId);

        if (user == null)
            return Forbidden("User account not found");

        var facility = await facilityService.Create(user, req.Name, req.Address, req.Location);

        return Created(await ToFacilityResponse(facility, userId));
    }

    [HttpPost("{facilityId:guid}/units")]
    public async Task<IActionResult> CreateUnit(Guid facilityId, [FromBody] CreateFacilityUnitReq req)
    {
        var userId = User.GetCallerId();
        var parent = await facilityService.FindById(userId, facilityId);
        if (parent == null || !await facilityService.IsOwnerOrManager(userId, facilityId))
            return NotFound("Facility not found");

        try
        {
            var unit = await facilityService.CreateUnit(parent, req);
            return Created(await ToFacilityResponse(unit, userId));
        }
        catch (DbUpdateConcurrencyException)
        {
            return Conflict("The facility has changed. Reload and try again.");
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ex.Message);
        }
    }

    [HttpGet("{facilityId:guid}")]
    [ProducesResponseType(typeof(FacilityRes), 200)]
    [ProducesResponseType(typeof(GenericRes), 404)]
    public async Task<IActionResult> GetOne(Guid facilityId)
    {
        var userId = User.GetCallerId();
        var facility = await facilityService.FindById(userId, facilityId);

        if (facility == null)
            return NotFound("Facility not found");

        return Ok(await ToFacilityResponse(facility, userId));
    }

    [HttpPut("{facilityId:guid}")]
    [ProducesResponseType(typeof(FacilityRes), 200)]
    [ProducesResponseType(typeof(GenericRes), 400)]
    [ProducesResponseType(typeof(GenericRes), 403)]
    [ProducesResponseType(typeof(GenericRes), 404)]
    public async Task<IActionResult> Update(Guid facilityId, [FromBody] UpdateFacilityReq req)
    {
        var userId = User.GetCallerId();
        var facility = await facilityService.FindById(userId, facilityId);

        if (facility == null)
            return NotFound("Facility not found");

        if (!await facilityService.IsOwnerOrManager(userId, facility.Id))
            return Forbidden("You cannot update this facility");

        if (facility.IsArchived)
            return BadRequest("This facility is archived");

        facility = await facilityService.Update(facility, req.Name, req.Address, req.Location);

        return Ok(await ToFacilityResponse(facility, userId));
    }

    [HttpPost("{facilityId:guid}/archive")]
    [ProducesResponseType(typeof(FacilityRes), 200)]
    [ProducesResponseType(typeof(GenericRes), 400)]
    [ProducesResponseType(typeof(GenericRes), 403)]
    [ProducesResponseType(typeof(GenericRes), 404)]
    public async Task<IActionResult> Archive(Guid facilityId)
    {
        var userId = User.GetCallerId();
        var facility = await facilityService.FindById(userId, facilityId);

        if (facility == null)
            return NotFound("Facility not found");

        var ownerOnlyFailure = await RejectUnlessOwner(userId, facility, "archive this facility");
        if (ownerOnlyFailure != null)
            return ownerOnlyFailure;

        if (facility.IsArchived)
            return BadRequest("This facility is already archived");

        try
        {
            await facilityService.Archive(facility);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ex.Message);
        }

        return Ok(await ToFacilityResponse(facility, userId));
    }

    [HttpDelete("{facilityId:guid}/managers/{managerId:guid}")]
    [ProducesResponseType(200)]
    [ProducesResponseType(typeof(GenericRes), 400)]
    [ProducesResponseType(typeof(GenericRes), 403)]
    [ProducesResponseType(typeof(GenericRes), 404)]
    public async Task<IActionResult> RemoveManager(Guid facilityId, Guid managerId)
    {
        var userId = User.GetCallerId();
        var facility = await facilityService.FindById(userId, facilityId);

        if (facility == null)
            return NotFound("Facility not found");

        if (!await facilityService.IsOwnerOrManager(userId, facility.Id))
            return Forbidden("You cannot remove managers from this facility");

        if (facility.IsArchived)
            return BadRequest("This facility is archived");

        if (!await facilityService.RemoveManager(facility, managerId))
            return NotFound("Manager not found");

        return Ok("Manager removed successfully");
    }

    [HttpDelete("{facilityId:guid}/owners/{ownerId:guid}")]
    [ProducesResponseType(200)]
    [ProducesResponseType(typeof(GenericRes), 400)]
    [ProducesResponseType(typeof(GenericRes), 403)]
    [ProducesResponseType(typeof(GenericRes), 404)]
    public async Task<IActionResult> RemoveOwner(Guid facilityId, Guid ownerId)
    {
        var userId = User.GetCallerId();
        var facility = await facilityService.FindById(userId, facilityId);

        if (facility == null)
            return NotFound("Facility not found");

        var ownerOnlyFailure = await RejectUnlessOwner(userId, facility, "remove an owner from this facility");
        if (ownerOnlyFailure != null)
            return ownerOnlyFailure;

        if (facility.IsArchived)
            return BadRequest("This facility is archived");

        if (facility.Owners.All(x => x.Id != ownerId))
            return NotFound("Owner not found");

        if (facility.Owners.Count == 1 && (facility.Parent?.Owners.Count ?? 0) == 0)
            return BadRequest("A facility must have at least one owner");

        await facilityService.RemoveOwner(facility, ownerId);

        return Ok("Owner removed successfully");
    }

    [HttpPost("{facilityId:guid}/owners/{ownerId:guid}/demote")]
    [ProducesResponseType(typeof(FacilityRes), 200)]
    [ProducesResponseType(typeof(GenericRes), 400)]
    [ProducesResponseType(typeof(GenericRes), 403)]
    [ProducesResponseType(typeof(GenericRes), 404)]
    public async Task<IActionResult> DemoteOwner(Guid facilityId, Guid ownerId)
    {
        var userId = User.GetCallerId();
        var facility = await facilityService.FindById(userId, facilityId);

        if (facility == null)
            return NotFound("Facility not found");

        var ownerOnlyFailure = await RejectUnlessOwner(userId, facility, "demote an owner of this facility");
        if (ownerOnlyFailure != null)
            return ownerOnlyFailure;

        if (facility.IsArchived)
            return BadRequest("This facility is archived");

        if (facility.Owners.All(x => x.Id != ownerId))
            return NotFound("Owner not found");

        if (facility.Owners.Count == 1 && (facility.Parent?.Owners.Count ?? 0) == 0)
            return BadRequest("A facility must have at least one owner");

        await facilityService.DemoteOwner(facility, ownerId);

        return Ok(await ToFacilityResponse(facility, userId));
    }

    [HttpPost("{facilityId:guid}/tenancy/renew")]
    [ProducesResponseType(typeof(FacilityRes), 200)]
    public Task<IActionResult> RenewTenancy(Guid facilityId, [FromBody] RenewTenancyReq req) =>
        ChangeTenancy(facilityId, facility => facilityService.RenewTenancy(facility, req));

    [HttpPut("{facilityId:guid}/tenancy/rent")]
    [ProducesResponseType(typeof(FacilityRes), 200)]
    public Task<IActionResult> SetRent(Guid facilityId, [FromBody] SetRentReq req) =>
        ChangeTenancy(facilityId, facility => facilityService.SetRent(facility, req));

    [HttpPost("{facilityId:guid}/tenancy/payments")]
    [ProducesResponseType(typeof(FacilityRes), 200)]
    public Task<IActionResult> RecordRentPayment(Guid facilityId, [FromBody] RecordRentPaymentReq req) =>
        ChangeTenancy(facilityId, facility => facilityService.RecordRentPayment(facility, req));

    [HttpDelete("{facilityId:guid}/tenancy")]
    [ProducesResponseType(typeof(FacilityRes), 200)]
    public Task<IActionResult> EndTenancy(Guid facilityId) =>
        ChangeTenancy(facilityId, facilityService.EndTenancy);

    private async Task<IActionResult> ChangeTenancy(Guid facilityId, Func<Facility, Task> change)
    {
        var userId = User.GetCallerId();
        var facility = await facilityService.FindById(userId, facilityId);

        if (facility == null)
            return NotFound("Facility not found");

        if (!await facilityService.IsOwnerOrManager(userId, facility.Id))
            return Forbidden("You cannot manage this tenancy");

        if (facility.IsArchived)
            return BadRequest("This facility is archived");

        if (facility.Tenant == null)
            return BadRequest("There is no current tenancy");

        try
        {
            await change(facility);
        }
        catch (DbUpdateConcurrencyException)
        {
            return Conflict("The tenancy has changed. Reload the facility and try again.");
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ex.Message);
        }

        return Ok(await ToFacilityResponse(facility, userId));
    }

    [HttpGet("{facilityId:guid}/documents")]
    [ProducesResponseType(typeof(List<DocumentRes>), 200)]
    [ProducesResponseType(typeof(GenericRes), 403)]
    [ProducesResponseType(typeof(GenericRes), 404)]
    public async Task<IActionResult> GetDocuments(Guid facilityId)
    {
        var userId = User.GetCallerId();
        var documents = await facilityService.GetAllDocuments(userId, facilityId);

        return Ok(Mapper.Map<List<DocumentRes>>(documents));
    }

    [HttpPost("{facilityId:guid}/documents")]
    [ProducesResponseType(typeof(DocumentRes), 201)]
    [ProducesResponseType(typeof(GenericRes), 403)]
    [ProducesResponseType(typeof(GenericRes), 404)]
    public async Task<IActionResult> CreateDocument(Guid facilityId, [FromForm] UploadDocumentReq req)
    {
        var userId = User.GetCallerId();
        var user = await userService.FindById(userId);

        if (user == null)
            return Forbidden("User account not found");

        var facility = await facilityService.FindById(userId, facilityId);

        if (facility == null)
            return NotFound("Facility not found");

        if (!await facilityService.IsOwnerOrManager(userId, facility.Id))
            return Forbidden("You cannot upload documents to this facility");

        await using var stream = req.File.OpenReadStream();
        var result = await mediaService.UploadAsync(req.File.FileName, stream);

        if (result == null)
            return BadRequest("Document upload failed.");

        var document = await facilityService.AddDocument(facility, user, req.Type, result);

        return Created(Mapper.Map<DocumentRes>(document));
    }

    [HttpGet("{facilityId:guid}/documents/{documentId:guid}/content")]
    [ProducesResponseType(200)]
    [ProducesResponseType(typeof(GenericRes), 404)]
    public async Task<IActionResult> GetDocumentContent(Guid facilityId, Guid documentId)
    {
        var userId = User.GetCallerId();
        var document = await facilityService.FindDocument(userId, facilityId, documentId);

        if (document == null)
            return NotFound("Document not found");

        var stream = await mediaService.OpenReadAsync(document.ExternalId);
        if (stream == null)
            return NotFound("Document not found");

        return File(stream, document.MimeType, document.FileName);
    }

    [HttpDelete("{facilityId:guid}/documents/{documentId:guid}")]
    [ProducesResponseType(200)]
    [ProducesResponseType(typeof(GenericRes), 404)]
    public async Task<IActionResult> DeleteDocument(Guid facilityId, Guid documentId)
    {
        var userId = User.GetCallerId();
        var document = await facilityService.FindDocument(userId, facilityId, documentId);

        if (document == null)
            return NotFound("Document not found");

        await mediaService.DeleteAsync(document.ExternalId);
        await documentService.Delete(document);

        return Ok("Document deleted successfully");
    }

    [HttpGet("{facilityId:guid}/issues")]
    [ProducesResponseType(typeof(List<IssueRes>), 200)]
    [ProducesResponseType(typeof(GenericRes), 403)]
    [ProducesResponseType(typeof(GenericRes), 404)]
    public async Task<IActionResult> GetIssues(Guid facilityId)
    {
        var userId = User.GetCallerId();
        var issues = await issueService.GetAllForFacility(userId, facilityId);

        return Ok(Mapper.Map<List<IssueRes>>(issues));
    }

    private async Task<FacilityRes> ToFacilityResponse(Facility facility, Guid userId)
    {
        var response = Mapper.Map<FacilityRes>(facility);
        response.IsTenant = facility.Tenant?.User?.Id == userId;
        response.IsOwner = facility.IsOwnedBy(userId);
        response.IsManager = facility.IsManagedBy(userId);

        if (facility.Parent != null)
        {
            response.ParentName = facility.Parent.Name;
            response.CanViewParent = facility.Parent.IsOwnedBy(userId) || facility.Parent.IsManagedBy(userId);
            if (response.IsOwner || response.IsManager)
            {
                response.InheritedOwners = Mapper.Map<List<UserRes>>(facility.Parent.Owners);
                response.InheritedManagers = Mapper.Map<List<UserRes>>(facility.Parent.Managers);
            }
        }

        if (response.IsOwner || response.IsManager)
        {
            if (facility.IsBuilding)
                response.Units = await facilityService.GetUnits(userId, facility.Id);

            if (facility.Tenant != null)
                response.Tenant!.Periods = MapPeriods(facility.Tenant);

            response.PreviousTenancies = facility.PreviousTenants
                .OrderByDescending(x => x.EndedAt)
                .Select(tenant =>
                {
                    var tenancy = Mapper.Map<TenantRes>(tenant);
                    tenancy.Periods = MapPeriods(tenant);
                    return tenancy;
                })
                .ToList();
        }

        return response;
    }

    private List<TenancyPeriodRes> MapPeriods(Tenant tenant) =>
        Mapper.Map<List<TenancyPeriodRes>>(tenant.History.OrderByDescending(x => x.CreatedAt).ToList());

    private async Task<IActionResult?> RejectUnlessOwner(Guid userId, Facility facility, string action)
    {
        if (await facilityService.IsOwner(userId, facility.Id))
            return null;

        if (await facilityService.IsOwnerOrManager(userId, facility.Id) && facility.Owners.Count == 0)
            return Forbidden($"This facility has no owner. Invite an owner before you can {action}.");

        return Forbidden($"You cannot {action}");
    }
}
