using FacilityHub.Extensions;
using FacilityHub.Models.Data;
using FacilityHub.Models.Request;
using FacilityHub.Models.Response;
using FacilityHub.Services.Implementations;
using MapsterMapper;
using Microsoft.AspNetCore.Mvc;

namespace FacilityHub.Controllers;

[Route("api/facilities/{facilityId:guid}/maintenance-schedules")]
public class MaintenanceSchedulesController(IMapper mapper, MaintenanceScheduleService schedules) : ApiController(mapper)
{
    [HttpGet]
    public async Task<IActionResult> GetAll(Guid facilityId)
    {
        var result = await schedules.GetAll(User.GetCallerId(), facilityId);
        return result is null ? NotFound("Facility not found") : Ok(result.Select(ToResponse));
    }

    [HttpPost]
    public async Task<IActionResult> Create(Guid facilityId, MaintenanceScheduleReq req)
    {
        var schedule = await schedules.Create(User.GetCallerId(), facilityId, req);
        return schedule is null ? NotFound("Facility not found") : Created(ToResponse(schedule));
    }

    [HttpPatch("{id:guid}")]
    public async Task<IActionResult> SetPaused(Guid facilityId, Guid id, MaintenancePauseReq req) =>
        await schedules.SetPaused(User.GetCallerId(), facilityId, id, req.IsPaused)
            ? Ok("Schedule updated") : NotFound("Schedule not found");

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid facilityId, Guid id) =>
        await schedules.Delete(User.GetCallerId(), facilityId, id)
            ? Ok("Schedule deleted") : NotFound("Schedule not found");

    private static MaintenanceScheduleRes ToResponse(MaintenanceSchedule x) =>
        new(x.Id, x.TaskName, x.Category, x.Priority, x.IntervalMonths, x.StartDate, x.NextDueDate, x.IsPaused);
}
