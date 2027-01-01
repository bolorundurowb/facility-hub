using Coravel.Invocable;
using FacilityHub.DataContext;
using FacilityHub.Models.Data;
using Microsoft.EntityFrameworkCore;

namespace FacilityHub.Services.Implementations;

public class MaintenanceScheduleRunner(FacilityHubDbContext db) : IInvocable
{
    public Task Invoke() => RunAsync(DateOnly.FromDateTime(DateTime.UtcNow));

    public async Task RunAsync(DateOnly today)
    {
        var ids = await db.MaintenanceSchedules.AsNoTracking()
            .Where(x => !x.IsPaused && !x.IsDeleted && !x.Facility.IsArchived && x.NextDueDate <= today)
            .Select(x => x.Id).ToListAsync();

        foreach (var id in ids)
        {
            await using var transaction = await db.Database.BeginTransactionAsync();
            // Serialise the check and insert across application instances.
            var schedule = await db.MaintenanceSchedules
                .FromSqlInterpolated($"""SELECT * FROM "MaintenanceSchedules" WHERE "Id" = {id} FOR UPDATE""")
                .SingleAsync();
            await db.Entry(schedule).Reference(x => x.Facility).LoadAsync();

            if (!schedule.IsPaused && !schedule.IsDeleted && !schedule.Facility.IsArchived
                && schedule.NextDueDate <= today
                && !await db.Issues.AnyAsync(x => x.MaintenanceScheduleId == id
                    && x.MaintenanceDueDate == schedule.NextDueDate))
            {
                db.Issues.Add(Issue.ForMaintenance(schedule));
                await db.SaveChangesAsync();
            }
            await transaction.CommitAsync();
            db.ChangeTracker.Clear();
        }
    }
}
