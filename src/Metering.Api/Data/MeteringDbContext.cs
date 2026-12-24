using Microsoft.EntityFrameworkCore;

namespace Metering.Api.Data;

public sealed class MeteringDbContext(DbContextOptions<MeteringDbContext> options)
    : DbContext(options)
{
    public DbSet<Reading> Readings => Set<Reading>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Reading>(e =>
        {
            e.Property(r => r.MeterId).HasMaxLength(50);
            e.HasIndex(r => new { r.MeterId, r.TakenOn });
        });
    }
}
