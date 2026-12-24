using Microsoft.EntityFrameworkCore;

namespace VoltBill.Messaging;

// The id of every message we already handled (lecture 7.7).
public sealed class InboxMessage(string id)
{
    public string Id { get; private set; } = id;
    public DateTimeOffset ProcessedAt { get; private set; } = DateTimeOffset.UtcNow;
}

public interface IHasInbox
{
    DbSet<InboxMessage> Inbox { get; }
}

public static class MessagingModelBuilderExtensions
{
    public static ModelBuilder AddOutbox(this ModelBuilder model)
    {
        model.Entity<OutboxMessage>(e =>
        {
            e.ToTable("OutboxMessages");
            e.HasKey(m => m.Id);
            e.Property(m => m.Type).HasMaxLength(200);
            e.Property(m => m.RoutingKey).HasMaxLength(200);
            e.HasIndex(m => m.SentAt);
        });
        return model;
    }

    public static ModelBuilder AddInbox(this ModelBuilder model)
    {
        model.Entity<InboxMessage>(e =>
        {
            e.ToTable("InboxMessages");
            e.HasKey(m => m.Id);   // a primary key: two copies can never both be saved
            e.Property(m => m.Id).HasMaxLength(100);
        });
        return model;
    }
}
