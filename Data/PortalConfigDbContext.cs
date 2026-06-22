using Microsoft.EntityFrameworkCore;
using PortalConfigAdmin.Data.Entities;

namespace PortalConfigAdmin.Data;

public class PortalConfigDbContext : DbContext
{
    public PortalConfigDbContext(DbContextOptions<PortalConfigDbContext> options) : base(options) { }

    public DbSet<FundingEntity> FundingEntities => Set<FundingEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<FundingEntity>()
            .HasIndex(e => e.Slug).IsUnique();
        modelBuilder.Entity<FundingEntity>()
            .HasIndex(e => e.PrimaryHostname).IsUnique();
    }
}
