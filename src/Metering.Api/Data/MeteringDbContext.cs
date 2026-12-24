using Microsoft.EntityFrameworkCore;
using VoltBill.Messaging;

namespace Metering.Api.Data;

public sealed class MeteringDbContext(DbContextOptions<MeteringDbContext> options)
    : DbContext(options), IHasOutbox
{
    public DbSet<Reading> Readings => Set<Reading>();
    public DbSet<OutboxMessage> Outbox => Set<OutboxMessage>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Reading>(e =>
        {
            e.Property(r => r.MeterId).HasMaxLength(50);
            e.HasIndex(r => new { r.MeterId, r.TakenOn });
        });

        modelBuilder.AddOutbox();
    }
}
