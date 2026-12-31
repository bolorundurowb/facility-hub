using FacilityHub.Models.Data;

namespace FacilityHub.Extensions;

public static class FacilityQueryExtensions
{
    public static IQueryable<Facility> OwnedBy(this IQueryable<Facility> facilities, Guid userId) =>
        facilities.Where(x => x.Owners.Any(y => y.Id == userId)
            || x.Parent != null && x.Parent.Owners.Any(y => y.Id == userId));

    public static IQueryable<Facility> ManagedBy(this IQueryable<Facility> facilities, Guid userId) =>
        facilities.Where(x => x.Managers.Any(y => y.Id == userId)
            || x.Parent != null && x.Parent.Managers.Any(y => y.Id == userId));

    public static IQueryable<Facility> AdministeredBy(this IQueryable<Facility> facilities, Guid userId) =>
        facilities.Where(x => x.Owners.Any(y => y.Id == userId) || x.Managers.Any(y => y.Id == userId)
            || x.Parent != null && (x.Parent.Owners.Any(y => y.Id == userId)
                || x.Parent.Managers.Any(y => y.Id == userId)));

    public static IQueryable<Facility> VisibleTo(this IQueryable<Facility> facilities, Guid userId) =>
        facilities.Where(x => x.Tenant!.User!.Id == userId
            || x.Owners.Any(y => y.Id == userId) || x.Managers.Any(y => y.Id == userId)
            || x.Parent != null && (x.Parent.Owners.Any(y => y.Id == userId) || x.Parent.Managers.Any(y => y.Id == userId)));
}
