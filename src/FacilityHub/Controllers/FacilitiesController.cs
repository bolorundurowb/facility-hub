using FacilityHub.Extensions;
using FacilityHub.Models.DTOs;
using FacilityHub.Models.Request;
using FacilityHub.Models.Response;
using FacilityHub.Services.Interfaces;
using MapsterMapper;
using Microsoft.AspNetCore.Mvc;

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

        return Created(Mapper.Map<FacilityRes>(facility));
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

        var response = Mapper.Map<FacilityRes>(facility);
        response.IsTenant = facility.Tenant?.User?.Id == userId;

        return Ok(response);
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
}
