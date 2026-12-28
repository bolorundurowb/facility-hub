using FacilityHub.Models.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FacilityHub.DataContext.EntityConfigurations;

public class LeaseExpiryReminderEntityConfiguration : IEntityTypeConfiguration<LeaseExpiryReminder>
{
    public void Configure(EntityTypeBuilder<LeaseExpiryReminder> builder)
    {
        builder.HasKey(x => new { x.TenantId, x.PeriodStart, x.PeriodEnd, x.DaysBeforeExpiry, x.EmailAddress });
        builder.HasOne<Tenant>().WithMany().HasForeignKey(x => x.TenantId).OnDelete(DeleteBehavior.Cascade);
    }
}
