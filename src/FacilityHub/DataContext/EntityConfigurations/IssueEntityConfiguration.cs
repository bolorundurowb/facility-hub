using FacilityHub.Enums;
using FacilityHub.Models.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FacilityHub.DataContext.EntityConfigurations;

public class IssueEntityConfiguration : BaseEntityConfiguration<Issue>
{
    public override void Configure(EntityTypeBuilder<Issue> builder)
    {
        builder.Property(x => x.Log)
            .HasColumnType("jsonb");

        builder.Property(x => x.Repairer)
            .HasColumnType("jsonb");

        // Existing rows receive these values when the columns are added.
        // The sentinel is unused so that Low and Plumbing are stored as reported.
        builder.Property(x => x.Priority)
            .HasDefaultValue(IssuePriority.Medium)
            .HasSentinel((IssuePriority)(-1));

        builder.Property(x => x.Category)
            .HasDefaultValue(IssueCategory.Other)
            .HasSentinel((IssueCategory)(-1));

        builder.Property(x => x.EstimatedCost).HasPrecision(18, 2);
        builder.Property(x => x.ActualCost).HasPrecision(18, 2);
        builder.Property(x => x.CostCurrency).HasMaxLength(3);
        builder.HasOne<Document>().WithMany()
            .HasForeignKey(x => x.InvoiceDocumentId)
            .OnDelete(DeleteBehavior.SetNull);

        base.Configure(builder);
    }
}
