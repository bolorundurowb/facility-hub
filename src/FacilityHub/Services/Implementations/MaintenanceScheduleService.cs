using FacilityHub.DataContext;
using FacilityHub.Models.Data;
using FacilityHub.Models.Request;
using Microsoft.EntityFrameworkCore;

namespace FacilityHub.Services.Implementations;

public class MaintenanceScheduleService(FacilityHubDbContext db)
{
    private IQueryable<Facility> ManagedFacilities(Guid userId) => db.Facilities.Where(x =>
        !x.IsArchived && (x.Owners.Any(u => u.Id == userId) || x.Managers.Any(u => u.Id == userId)));

    private IQueryable<MaintenanceSchedule> ManagedSchedules(Guid userId, Guid facilityId) =>
        db.MaintenanceSchedules.Where(x => !x.IsDeleted && x.FacilityId == facilityId
            && ManagedFacilities(userId).Any(f => f.Id == x.FacilityId));

    public async Task<List<MaintenanceSchedule>?> GetAll(Guid userId, Guid facilityId)
    {
        if (!await ManagedFacilities(userId).AnyAsync(x => x.Id == facilityId))
            return null;

        return await ManagedSchedules(userId, facilityId).OrderBy(x => x.NextDueDate).ToListAsync();
    }

    public async Task<MaintenanceSchedule?> Create(Guid userId, Guid facilityId, MaintenanceScheduleReq req)
    {
        if (!await ManagedFacilities(userId).AnyAsync(x => x.Id == facilityId))
            return null;

        var schedule = new MaintenanceSchedule(facilityId, req.TaskName, req.Category, req.Priority,
            req.IntervalMonths, req.StartDate);
        db.MaintenanceSchedules.Add(schedule);
        await db.SaveChangesAsync();
        return schedule;
    }

    public async Task<bool> SetPaused(Guid userId, Guid facilityId, Guid id, bool paused)
    {
        var schedule = await ManagedSchedules(userId, facilityId).SingleOrDefaultAsync(x => x.Id == id);
        if (schedule is null)
            return false;

        schedule.SetPaused(paused);
        await db.SaveChangesAsync();
        return true;
    }

    public async Task<bool> Delete(Guid userId, Guid facilityId, Guid id)
    {
        var schedule = await ManagedSchedules(userId, facilityId).SingleOrDefaultAsync(x => x.Id == id);
        if (schedule is null)
            return false;

        schedule.Delete();
        await db.SaveChangesAsync();
        return true;
    }
}
