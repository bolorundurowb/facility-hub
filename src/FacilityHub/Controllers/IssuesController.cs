using FacilityHub.Enums;
using FacilityHub.Extensions;
using FacilityHub.Models.Data;
using FacilityHub.Models.Request;
using FacilityHub.Models.Response;
using FacilityHub.Services.Interfaces;
using MapsterMapper;
using Microsoft.AspNetCore.Mvc;

namespace FacilityHub.Controllers;

public class IssuesController(
    IMapper mapper,
    IFacilityService facilityService,
    IIssueService issueService,
    IUserService userService,
    IMediaHandlerService mediaService,
    IDocumentService documentService, IContractorService contractorService)
    : ApiController(mapper)
{
    [HttpGet("")]
    [ProducesResponseType(typeof(PagedRes<IssueRes>), 200)]
    public async Task<IActionResult> GetAll([FromQuery] IssueListReq req)
    {
        var userId = User.GetCallerId();
        var issues = await issueService.GetAll(userId, req);

        return Ok(new PagedRes<IssueRes>(
            Mapper.Map<List<IssueRes>>(issues.Items),
            req.Page,
            req.PageSize,
            issues.TotalCount));
    }

    [HttpGet("{issueId:guid}")]
    [ProducesResponseType(typeof(IssueRes), 200)]
    [ProducesResponseType(typeof(GenericRes), 404)]
    public async Task<IActionResult> GetOne(Guid issueId)
    {
        var userId = User.GetCallerId();
        var issue = await issueService.FindById(userId, issueId);

        if (issue == null)
            return NotFound("Issue not found");

        var user = await userService.FindById(userId);
        return Ok(await ToIssueRes(issue, userId, user));
    }

    [HttpPost("report")]
    [ProducesResponseType(typeof(IssueRes), 201)]
    [ProducesResponseType(typeof(GenericRes), 404)]
    public async Task<IActionResult> Report([FromBody] ReportIssueReq req)
    {
        var userId = User.GetCallerId();
        var user = await userService.FindById(userId);

        if (user == null)
            return Forbidden("User account not found");

        var facility = await facilityService.FindById(userId, req.FacilityId);

        // FindById also returns a facility to its tenant, which is intended here: tenants, owners and
        // managers may all report issues.
        if (facility == null)
            return Forbidden("You cannot report issues on this facility");

        var issue = await issueService.Create(facility, user, req.OccurredAt, req.Description, req.Location,
            req.RemedialAction, req.Priority ?? IssuePriority.Medium, req.Category!.Value);

        return Created(await ToIssueRes(issue, userId, user));
    }

    [HttpGet("{issueId:guid}/documents")]
    [ProducesResponseType(typeof(List<DocumentRes>), 200)]
    public async Task<IActionResult> GetOneDocuments(Guid issueId)
    {
        var userId = User.GetCallerId();
        var documents = await issueService.GetAllDocuments(userId, issueId);

        return Ok(Mapper.Map<List<DocumentRes>>(documents));
    }

    [HttpPost("{issueId:guid}/documents")]
    [ProducesResponseType(typeof(DocumentRes), 201)]
    [ProducesResponseType(typeof(GenericRes), 403)]
    [ProducesResponseType(typeof(GenericRes), 404)]
    public async Task<IActionResult> CreateDocument(Guid issueId, [FromForm] UploadIssueDocumentReq req)
    {
        var userId = User.GetCallerId();
        var user = await userService.FindById(userId);

        if (user == null)
            return Forbidden("User account not found");

        var issue = await issueService.FindById(userId, issueId);

        if (issue == null)
            return NotFound("Issue not found");

        if (!await CanContribute(issue, userId))
            return Forbidden("Shared building issues are read-only for unit tenants");

        await using var stream = req.File.OpenReadStream();
        var result = await mediaService.UploadAsync(req.File.FileName, stream);

        if (result == null)
            return BadRequest("Document upload failed.");

        var document = await issueService.AddDocument(issue, user, req.Type, result);

        return Created(Mapper.Map<DocumentRes>(document));
    }

    [HttpGet("{issueId:guid}/documents/{documentId:guid}/content")]
    [ProducesResponseType(200)]
    [ProducesResponseType(typeof(GenericRes), 404)]
    public async Task<IActionResult> GetDocumentContent(Guid issueId, Guid documentId)
    {
        var userId = User.GetCallerId();
        var document = await issueService.FindDocument(userId, issueId, documentId);

        if (document == null)
            return NotFound("Document not found");

        var stream = await mediaService.OpenReadAsync(document.ExternalId);
        if (stream == null)
            return NotFound("Document not found");

        return File(stream, document.MimeType, document.FileName);
    }

    [HttpDelete("{issueId:guid}/documents/{documentId:guid}")]
    [ProducesResponseType(200)]
    [ProducesResponseType(typeof(GenericRes), 404)]
    public async Task<IActionResult> DeleteDocument(Guid issueId, Guid documentId)
    {
        var userId = User.GetCallerId();
        var document = await issueService.FindDocument(userId, issueId, documentId);

        if (document == null)
            return NotFound("Document not found");

        var issue = await issueService.FindById(userId, issueId);
        if (issue == null || !await CanContribute(issue, userId))
            return NotFound("Document not found");

        await mediaService.DeleteAsync(document.ExternalId);
        await documentService.Delete(document);

        return Ok("Document deleted successfully");
    }

    [HttpGet("{issueId:guid}/logs")]
    [ProducesResponseType(typeof(List<IssueLogEntry>), 200)]
    [ProducesResponseType(typeof(GenericRes), 403)]
    [ProducesResponseType(typeof(GenericRes), 404)]
    public async Task<IActionResult> GetLogs(Guid issueId)
    {
        var userId = User.GetCallerId();
        var user = await userService.FindById(userId);

        if (user == null)
            return Forbidden("User account not found");

        var issue = await issueService.FindById(userId, issueId);

        if (issue == null)
            return NotFound("Issue not found");

        var logs = await issueService.GetLogs(userId, issueId);

        return Ok(logs);
    }

    [HttpGet("{issueId:guid}/comments")]
    [ProducesResponseType(typeof(List<IssueCommentRes>), 200)]
    [ProducesResponseType(typeof(GenericRes), 404)]
    public async Task<IActionResult> GetComments(Guid issueId)
    {
        var userId = User.GetCallerId();
        var issue = await issueService.FindById(userId, issueId);

        if (issue == null)
            return NotFound("Issue not found");

        var comments = await issueService.GetComments(userId, issueId);

        return Ok(Mapper.Map<List<IssueCommentRes>>(comments));
    }

    [HttpPost("{issueId:guid}/comments")]
    [ProducesResponseType(typeof(IssueCommentRes), 201)]
    [ProducesResponseType(typeof(GenericRes), 403)]
    [ProducesResponseType(typeof(GenericRes), 404)]
    public async Task<IActionResult> AddComment(Guid issueId, [FromBody] AddIssueCommentReq req)
    {
        var userId = User.GetCallerId();
        var user = await userService.FindById(userId);

        if (user == null)
            return Forbidden("User account not found");

        var issue = await issueService.FindById(userId, issueId);

        if (issue == null)
            return NotFound("Issue not found");

        if (!await CanContribute(issue, userId))
            return Forbidden("Shared building issues are read-only for unit tenants");

        var comment = await issueService.AddComment(issue, user, req.Body);

        return Created(Mapper.Map<IssueCommentRes>(comment));
    }

    [HttpPatch("{issueId:guid}/repair-costs")]
    [ProducesResponseType(typeof(IssueRes), 200)]
    public async Task<IActionResult> SetRepairCosts(Guid issueId, [FromBody] RepairCostsReq req)
    {
        var userId = User.GetCallerId();
        var issue = await issueService.FindById(userId, issueId);

        if (issue == null)
            return NotFound("Issue not found");

        if (!await facilityService.IsOwnerOrManager(userId, issue.Facility.Id))
            return Forbidden("You cannot manage this issue");

        if (req.InvoiceDocumentId is { } documentId &&
            await issueService.FindDocument(userId, issueId, documentId) == null)
            return NotFound("Invoice document not found on this issue");

        await issueService.SetRepairCosts(issue, req);
        return Ok(await ToIssueRes(issue, userId, await userService.FindById(userId)));
    }

    [HttpPatch("{issueId:guid}/priority")]
    [ProducesResponseType(typeof(IssueRes), 200)]
    [ProducesResponseType(typeof(GenericRes), 403)]
    [ProducesResponseType(typeof(GenericRes), 404)]
    public async Task<IActionResult> UpdatePriority(Guid issueId, [FromBody] UpdateIssuePriorityReq req)
    {
        var userId = User.GetCallerId();
        var user = await userService.FindById(userId);

        if (user == null)
            return Forbidden("User account not found");

        var issue = await issueService.FindById(userId, issueId);

        if (issue == null)
            return NotFound("Issue not found");

        if (!await facilityService.IsOwnerOrManager(userId, issue.Facility.Id))
            return Forbidden("You cannot manage this issue");

        await issueService.ChangePriority(issue, req.Priority!.Value);

        return Ok(await ToIssueRes(issue, userId, user));
    }

    [HttpPatch("{issueId:guid}/validate")]
    [ProducesResponseType(typeof(IssueRes), 200)]
    [ProducesResponseType(typeof(GenericRes), 400)]
    [ProducesResponseType(typeof(GenericRes), 404)]
    public async Task<IActionResult> ValidateIssue(Guid issueId, [FromBody] IssueStatusChangeReq req)
    {
        var userId = User.GetCallerId();
        var user = await userService.FindById(userId);

        if (user == null)
            return Forbidden("User account not found");

        var issue = await issueService.FindById(userId, issueId);

        if (issue == null)
            return NotFound("Issue not found");

        if (!await facilityService.IsOwnerOrManager(userId, issue.Facility.Id))
            return Forbidden("You cannot manage this issue");

        if (!issue.CanValidate())
            return BadRequest("Issue cannot be validated");

        await issueService.MarkAsValidated(issue, user, req.Notes);

        return Ok(await ToIssueRes(issue, userId, user));
    }

    [HttpPatch("{issueId:guid}/schedule-repair")]
    [ProducesResponseType(typeof(IssueRes), 200)]
    [ProducesResponseType(typeof(GenericRes), 400)]
    [ProducesResponseType(typeof(GenericRes), 404)]
    public async Task<IActionResult> ScheduleRepair(Guid issueId, [FromBody] ReadyToRepairReq req)
    {
        var userId = User.GetCallerId();
        var user = await userService.FindById(userId);

        if (user == null)
            return Forbidden("User account not found");

        var issue = await issueService.FindById(userId, issueId);

        if (issue == null)
            return NotFound("Issue not found");

        if (!await facilityService.IsOwnerOrManager(userId, issue.Facility.Id))
            return Forbidden("You cannot manage this issue");

        if (!issue.CanScheduleRepair())
            return BadRequest("Issue cannot be scheduled for repair");

        var contractor = req.ContractorId.HasValue
            ? await contractorService.FindActive(userId, req.ContractorId.Value)
            : null;
        if (req.ContractorId.HasValue && contractor == null)
            return NotFound("Contractor not found");

        if (req.RepairCosts?.InvoiceDocumentId is { } documentId &&
            await issueService.FindDocument(userId, issueId, documentId) == null)
            return NotFound("Invoice document not found on this issue");

        await issueService.ScheduleRepair(issue, user, req.Notes, req.RepairerName, req.RepairerPhoneNumber,
            req.ScheduledRepairDate, req.ScheduledRepairStartTime, req.ScheduledRepairEndTime, req.RepairCosts, contractor);

        return Ok(await ToIssueRes(issue, userId, user));
    }

    [HttpPatch("{issueId:guid}/mark-as-duplicate")]
    [ProducesResponseType(typeof(IssueRes), 200)]
    [ProducesResponseType(typeof(GenericRes), 400)]
    [ProducesResponseType(typeof(GenericRes), 404)]
    public async Task<IActionResult> MarkIssueAsDuplicate(Guid issueId, [FromBody] IssueStatusChangeReq req)
    {
        var userId = User.GetCallerId();
        var user = await userService.FindById(userId);

        if (user == null)
            return Forbidden("User account not found");

        var issue = await issueService.FindById(userId, issueId);

        if (issue == null)
            return NotFound("Issue not found");

        if (!await facilityService.IsOwnerOrManager(userId, issue.Facility.Id))
            return Forbidden("You cannot manage this issue");

        if (!issue.CanMarkAsDuplicate())
            return BadRequest("Issue cannot be marked as a duplicate");

        await issueService.MarkAsDuplicate(issue, user, req.Notes);

        return Ok(await ToIssueRes(issue, userId, user));
    }

    [HttpPatch("{issueId:guid}/mark-as-repaired")]
    [ProducesResponseType(typeof(IssueRes), 200)]
    [ProducesResponseType(typeof(GenericRes), 400)]
    [ProducesResponseType(typeof(GenericRes), 404)]
    public async Task<IActionResult> MarkAsRepaired(Guid issueId, [FromBody] CompleteRepairReq req)
    {
        var userId = User.GetCallerId();
        var user = await userService.FindById(userId);

        if (user == null)
            return Forbidden("User account not found");

        var issue = await issueService.FindById(userId, issueId);

        if (issue == null)
            return NotFound("Issue not found");

        if (!await facilityService.IsOwnerOrManager(userId, issue.Facility.Id))
            return Forbidden("You cannot manage this issue");

        if (!issue.CanMarkAsRepaired())
            return BadRequest("Issue cannot be marked as repaired");

        if (req.RepairCosts?.InvoiceDocumentId is { } documentId &&
            await issueService.FindDocument(userId, issueId, documentId) == null)
            return NotFound("Invoice document not found on this issue");

        await issueService.MarkAsRepaired(issue, user, req.Notes, req.RepairCosts);

        return Ok(await ToIssueRes(issue, userId, user));
    }

    [HttpPatch("{issueId:guid}/close")]
    [ProducesResponseType(typeof(IssueRes), 200)]
    [ProducesResponseType(typeof(GenericRes), 400)]
    [ProducesResponseType(typeof(GenericRes), 404)]
    public async Task<IActionResult> MarkAsResolved(Guid issueId)
    {
        var userId = User.GetCallerId();
        var user = await userService.FindById(userId);

        if (user == null)
            return Forbidden("User account not found");

        var issue = await issueService.FindById(userId, issueId);

        if (issue == null)
            return NotFound("Issue not found");

        if (!issue.CanClose(user))
            return BadRequest("Issue cannot be closed/resolved");

        await issueService.MarkAsResolved(issue, user);

        return Ok(await ToIssueRes(issue, userId, user));
    }

    private async Task<IssueRes> ToIssueRes(Issue issue, Guid userId, User? user)
    {
        var response = Mapper.Map<IssueRes>(issue);
        response.CanManage = await facilityService.IsOwnerOrManager(userId, issue.Facility.Id);
        response.CanClose = user != null && issue.CanClose(user);
        response.CanContribute = await CanContribute(issue, userId);
        response.CanViewFacility = await facilityService.FindById(userId, issue.Facility.Id) != null;
        return response;
    }

    private async Task<bool> CanContribute(Issue issue, Guid userId) =>
        issue.Filer?.Id == userId || issue.FiledBy?.User?.Id == userId
            || await facilityService.IsOwnerOrManager(userId, issue.Facility.Id);

    [HttpPatch("{issueId:guid}/reopen")]
    [ProducesResponseType(typeof(IssueRes), 200)]
    [ProducesResponseType(typeof(GenericRes), 400)]
    [ProducesResponseType(typeof(GenericRes), 404)]
    public async Task<IActionResult> ReopenIssue(Guid issueId, [FromBody] ReopenIssueReq req)
    {
        var userId = User.GetCallerId();
        var user = await userService.FindById(userId);

        if (user == null)
            return Forbidden("User account not found");

        var issue = await issueService.FindById(userId, issueId);

        if (issue == null)
            return NotFound("Issue not found");

        if (!issue.CanReopen(user))
            return BadRequest("Issue cannot be reopened");

        await issueService.Reopen(issue, user, req.Reason);

        return Ok(await ToIssueRes(issue, userId, user));
    }
}
