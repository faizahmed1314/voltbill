using System.Diagnostics;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace VoltBill.Messaging;

// One row per event, saved in the same transaction as the business data (lecture 7.6).
public sealed class OutboxMessage
{
    public Guid Id { get; init; }
    public required string Type { get; init; }
    public required string RoutingKey { get; init; }
    public required string Payload { get; init; }
    public DateTimeOffset OccurredAt { get; init; }
    public string? TraceParent { get; init; }   // so the trace continues later (lecture 12.2)
    public DateTimeOffset? SentAt { get; set; }

    public static OutboxMessage From<TEvent>(TEvent evt) where TEvent : IIntegrationEvent => new()
    {
        Id = Guid.CreateVersion7(),
        Type = typeof(TEvent).Name,
        RoutingKey = TEvent.RoutingKey,
        Payload = JsonSerializer.Serialize(evt, EventJson.Options),
        OccurredAt = DateTimeOffset.UtcNow,
        TraceParent = Activity.Current?.Id,
    };
}

public interface IHasOutbox
{
    DbSet<OutboxMessage> Outbox { get; }
}

// Reads unsent rows, publishes them, marks them sent. At least once.
public sealed class OutboxPublisher<TDb>(
    IServiceScopeFactory scopes,
    RabbitMqPublisher publisher,
    ILogger<OutboxPublisher<TDb>> logger) : BackgroundService
    where TDb : DbContext, IHasOutbox
{
    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(1));
        while (await timer.WaitForNextTickAsync(ct))
        {
            try
            {
                await PublishPendingAsync(ct);
            }
            catch (Exception ex) when (!ct.IsCancellationRequested)
            {
                // RabbitMQ down, no queue bound yet, ...: the rows stay unsent, we try again.
                logger.LogWarning(ex, "Outbox publish failed, will retry");
            }
        }
    }

    private async Task PublishPendingAsync(CancellationToken ct)
    {
        using var scope = scopes.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<TDb>();

        var pending = await db.Outbox
            .Where(m => m.SentAt == null)
            .OrderBy(m => m.OccurredAt)
            .Take(50)
            .ToListAsync(ct);

        foreach (var message in pending)
        {
            // Continue the trace of the request that created the event.
            ActivityContext.TryParse(message.TraceParent, null, out var parent);
            using (var activity = Telemetry.Source.StartActivity(
                $"{message.Type} outbox", ActivityKind.Internal, parent))
            {
                await publisher.PublishAsync(message.Type, message.RoutingKey,
                    message.Id.ToString(), System.Text.Encoding.UTF8.GetBytes(message.Payload), ct);
            }

            message.SentAt = DateTimeOffset.UtcNow;
            await db.SaveChangesAsync(ct);   // crash before this line? we send it again: a duplicate
        }
    }
}
