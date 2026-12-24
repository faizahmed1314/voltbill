using Billing.Api.Domain;
using Microsoft.EntityFrameworkCore;
using VoltBill.Messaging;

namespace Billing.Api.Data;

public sealed class BillingDbContext(DbContextOptions<BillingDbContext> options)
    : DbContext(options), IHasOutbox, IHasInbox
{
    public DbSet<Bill> Bills => Set<Bill>();
    public DbSet<Account> Accounts => Set<Account>();
    public DbSet<TariffPlan> Tariffs => Set<TariffPlan>();
    public DbSet<OutboxMessage> Outbox => Set<OutboxMessage>();
    public DbSet<InboxMessage> Inbox => Set<InboxMessage>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Bill>(e =>
        {
            e.Property(b => b.Period).HasMaxLength(7);
            e.Property(b => b.CustomerEmail).HasMaxLength(200);
            e.Property(b => b.Status).HasConversion<string>().HasMaxLength(20);
            e.ComplexProperty(b => b.Total);
            e.ComplexCollection(b => b.Lines, lines => lines.ToJson());

            // One bill per customer per period, even if the bill run runs twice.
            e.HasIndex(b => new { b.Period, b.CustomerId }).IsUnique();

            // Lecture 12.5: "my bills" was slow. This index fixed it.
            e.HasIndex(b => b.CustomerId);
        });

        modelBuilder.Entity<Account>(e =>
        {
            e.HasKey(a => a.CustomerId);
            e.Property(a => a.MeterId).HasMaxLength(50);
            e.Property(a => a.Email).HasMaxLength(200);
            e.HasIndex(a => a.MeterId).IsUnique();
        });

        modelBuilder.Entity<TariffPlan>(e =>
        {
            e.ToTable("Tariffs");
            e.HasKey(t => t.Id);
            e.Property(t => t.Id).HasMaxLength(50);
            e.Property(t => t.Currency).HasMaxLength(3);
            e.ComplexCollection(t => t.Tiers, tiers => tiers.ToJson());
        });

        modelBuilder.AddOutbox();
        modelBuilder.AddInbox();
    }
}
