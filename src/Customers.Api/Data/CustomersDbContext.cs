using Microsoft.EntityFrameworkCore;
using VoltBill.Messaging;

namespace Customers.Api.Data;

public sealed class CustomersDbContext(DbContextOptions<CustomersDbContext> options)
    : DbContext(options), IHasOutbox
{
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<OutboxMessage> Outbox => Set<OutboxMessage>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Customer>(e =>
        {
            e.Property(c => c.Name).HasMaxLength(100);
            e.Property(c => c.Email).HasMaxLength(200);
            e.Property(c => c.MeterNumber).HasMaxLength(50);
            e.Property(c => c.PlanId).HasMaxLength(50);
            e.Property(c => c.Currency).HasMaxLength(3);
            e.HasIndex(c => c.Email).IsUnique();
            e.HasIndex(c => c.MeterNumber).IsUnique();
        });

        modelBuilder.AddOutbox();
    }
}
