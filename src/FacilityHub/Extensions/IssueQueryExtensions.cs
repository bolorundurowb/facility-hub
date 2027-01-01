using FacilityHub.Models.Data;

namespace FacilityHub.Extensions;

public static class IssueQueryExtensions
{
    public static IQueryable<Issue> VisibleTo(this IQueryable<Issue> issues, Guid userId) => issues.Where(x =>
        x.Filer!.Id == userId
        || x.FiledBy!.User!.Id == userId
        || x.Facility.Owners.Any(y => y.Id == userId)
        || x.Facility.Managers.Any(y => y.Id == userId)
        || x.Facility.Parent != null && (x.Facility.Parent.Owners.Any(y => y.Id == userId)
            || x.Facility.Parent.Managers.Any(y => y.Id == userId))
        || x.Facility.IsBuilding && x.FiledBy == null
            && x.Facility.Units.Any(y => !y.IsArchived && y.Tenant!.User!.Id == userId));
}
