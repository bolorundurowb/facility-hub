using FacilityHub.Models.Data;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FacilityHub.DataContext.EntityConfigurations;

public class ContractorEntityConfiguration : BaseEntityConfiguration<Contractor>
{
    public override void Configure(EntityTypeBuilder<Contractor> builder)
    {
        base.Configure(builder);
        builder.HasIndex(x => new { x.OwnerId, x.Archived });
    }
}
