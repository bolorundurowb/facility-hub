using FacilityHub.DataContext.Converters;
using FacilityHub.DataContext.EntityConfigurations;
using FacilityHub.Models.Data;
using Microsoft.EntityFrameworkCore;

namespace FacilityHub.DataContext;

public class FacilityHubDbContext(DbContextOptions<FacilityHubDbContext> options) : DbContext(options)
{
    public DbSet<Contractor> Contractors => Set<Contractor>();

    public DbSet<Document> Documents => Set<Document>();

    public DbSet<Facility> Facilities => Set<Facility>();

    public DbSet<FacilityInvitation> FacilityInvitations => Set<FacilityInvitation>();

    public DbSet<Issue> Issues => Set<Issue>();

    public DbSet<IssueComment> IssueComments => Set<IssueComment>();
    public DbSet<LeaseExpiryReminder> LeaseExpiryReminders => Set<LeaseExpiryReminder>();

    public DbSet<Tenant> Tenants => Set<Tenant>();

    public DbSet<User> Users => Set<User>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasPostgresExtension("uuid-ossp");

        modelBuilder.ApplyConfiguration(new ContractorEntityConfiguration());
        modelBuilder.ApplyConfiguration(new DocumentEntityConfiguration());
        modelBuilder.ApplyConfiguration(new FacilityEntityConfiguration());
        modelBuilder.ApplyConfiguration(new FacilityInvitationEntityConfiguration());
        modelBuilder.ApplyConfiguration(new IssueEntityConfiguration());
        modelBuilder.ApplyConfiguration(new IssueCommentEntityConfiguration());
        modelBuilder.ApplyConfiguration(new LeaseExpiryReminderEntityConfiguration());
        modelBuilder.ApplyConfiguration(new TenantEntityConfiguration());
        modelBuilder.ApplyConfiguration(new UserEntityConfiguration());

        base.OnModelCreating(modelBuilder);
    }

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder
            .Properties<DateTimeOffset>()
            .HaveConversion<DateTimeOffsetConverter>();
    }
}
