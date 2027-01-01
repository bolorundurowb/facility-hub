using FacilityHub.Models.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FacilityHub.DataContext.EntityConfigurations;

public class FacilityEntityConfiguration : BaseEntityConfiguration<Facility>
{
    public override void Configure(EntityTypeBuilder<Facility> builder)
    {
        builder.HasMany(x => x.PreviousTenants)
            .WithOne()
            .HasForeignKey("PreviousFacilityId")
            .OnDelete(DeleteBehavior.Restrict);

        builder.Property<Guid?>("TenantId").IsConcurrencyToken();
        builder.Property(x => x.IsBuilding).IsConcurrencyToken();
        builder.HasOne(x => x.Parent)
            .WithMany(x => x.Units)
            .HasForeignKey(x => x.ParentId)
            .OnDelete(DeleteBehavior.Restrict);

        base.Configure(builder);
    }
}
