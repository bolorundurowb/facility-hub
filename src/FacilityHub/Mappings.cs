using FacilityHub.Models.Data;
using FacilityHub.Models.DTOs;
using FacilityHub.Models.Response;
using Mapster;
using NetTopologySuite.Geometries;

namespace FacilityHub;

public class Mappings : IRegister
{
    public void Register(TypeAdapterConfig config)
    {
        config.NewConfig<Document, DocumentRes>()
            .Map(x => x.CreatedBy, y => y.CreatedBy == null ? null : y.CreatedBy.FullName())
            .Compile();

        config.NewConfig<Tenant, TenantRes>()
            .AfterMapping((model, vm) =>
            {
                vm.Name = model.User?.FullName() ?? model.Name;
                vm.EmailAddress = model.User?.EmailAddress ?? model.EmailAddress;
                vm.PhoneNumber = model.User?.PhoneNumber ?? model.PhoneNumber;
                var currentTenancy = model.History.MaxBy(x => x.CreatedAt);

                if (currentTenancy == null)
                    return;

                vm.StartsAt = currentTenancy.PeriodStart;
                vm.EndsAt = currentTenancy.PeriodEnd;
            })
            .Compile();

        config.NewConfig<Point, LocationDto>()
            .Map(x => x.Longitude, y => y.X)
            .Map(x => x.Latitude, y => y.Y)
            .Compile();

        config.NewConfig<IssueComment, IssueCommentRes>()
            .Map(x => x.AuthorName, y => y.Author == null ? null : y.Author.FullName())
            .Compile();

        config.NewConfig<Issue, IssueRes>()
            .AfterMapping((model, vm) =>
            {
                vm.FacilityId = model.Facility?.Id;
                vm.FacilityName = model.Facility?.Name;
                vm.IsBuildingWide = model.Facility?.IsBuilding == true && model.FiledBy == null;

                vm.FilerTenantId = model.FiledBy?.Id;
                vm.FilerUserId = model.Filer?.Id ?? model.FiledBy?.User?.Id;
                vm.FilerName = model.Filer?.FullName() ?? model.FiledBy?.User?.FullName() ?? model.FiledBy?.Name;
            })
            .Compile();
    }
}
