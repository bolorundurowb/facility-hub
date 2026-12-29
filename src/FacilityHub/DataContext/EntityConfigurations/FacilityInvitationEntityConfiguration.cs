using FacilityHub.Models.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FacilityHub.DataContext.EntityConfigurations;

public class FacilityInvitationEntityConfiguration : BaseEntityConfiguration<FacilityInvitation>
{
    public override void Configure(EntityTypeBuilder<FacilityInvitation> builder)
    {
        base.Configure(builder);
        builder.Property(x => x.ClaimToken).IsConcurrencyToken();
        builder.Property(x => x.IsClaimed).IsConcurrencyToken();
        builder.Property(x => x.IsRevoked).IsConcurrencyToken();
        builder.Property(x => x.ExpiresAt).IsConcurrencyToken();
    }
}
