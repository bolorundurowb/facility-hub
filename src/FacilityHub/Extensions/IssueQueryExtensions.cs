using FacilityHub.Models.Data;

namespace FacilityHub.Extensions;

public static class IssueQueryExtensions
{
    public static IQueryable<Issue> VisibleTo(this IQueryable<Issue> issues, Guid userId) => issues.Where(x =>
        x.Filer!.Id == userId
        || x.FiledBy!.User!.Id == userId
        || x.Facility.Owners.Any(y => y.Id == userId)
        || x.Facility.Managers.Any(y => y.Id == userId));
}
