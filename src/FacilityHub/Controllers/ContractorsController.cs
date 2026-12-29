using FacilityHub.Extensions;
using FacilityHub.Models.Request;
using FacilityHub.Models.Response;
using FacilityHub.Services.Interfaces;
using MapsterMapper;
using Microsoft.AspNetCore.Mvc;

namespace FacilityHub.Controllers;

public class ContractorsController(IMapper mapper, IContractorService contractors) : ApiController(mapper)
{
    [HttpGet]
    public async Task<IActionResult> GetAll() =>
        Ok(Mapper.Map<List<ContractorRes>>(await contractors.GetAll(User.GetCallerId())));

    [HttpPost]
    public async Task<IActionResult> Create(ContractorReq req) =>
        Created(Mapper.Map<ContractorRes>(await contractors.Create(User.GetCallerId(), req)));

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, ContractorReq req)
    {
        var contractor = await contractors.Update(User.GetCallerId(), id, req);
        return contractor == null ? NotFound("Contractor not found") : Ok(Mapper.Map<ContractorRes>(contractor));
    }

    [HttpPatch("{id:guid}/archive")]
    public async Task<IActionResult> Archive(Guid id) =>
        await contractors.Archive(User.GetCallerId(), id) ? Ok("Contractor archived") : NotFound("Contractor not found");
}
