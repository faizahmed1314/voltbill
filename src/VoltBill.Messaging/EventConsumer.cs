using System.Diagnostics;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace VoltBill.Messaging;

public sealed record MessageContext(string MessageId, string Type);

// Your code: what to do with one event. Runs in its own DI scope.
public interface IEventHandler<in TEvent> where TEvent : IIntegrationEvent
{
    Task HandleAsync(TEvent evt, MessageContext context, CancellationToken ct);
}

// A background consumer for one queue (lecture 7.4), with retries
// and a dead-letter queue (lecture 7.8).
public sealed record ConsumerOptions<TEvent>(string Queue) where TEvent : IIntegrationEvent;

public sealed class EventConsumer<TEvent>(
    ConsumerOptions<TEvent> options,
    IConnection connection,
    IServiceScopeFactory scopes,
    ILogger<EventConsumer<TEvent>> logger) : BackgroundService
    where TEvent : IIntegrationEvent
{
    private const int MaxAttempts = 3;
    private readonly string queue = options.Queue;
    private IChannel? _channel;

    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        var channel = await connection.CreateChannelAsync(cancellationToken: ct);
        _channel = channel;
        await channel.BasicQosAsync(prefetchSize: 0, prefetchCount: 10, global: false, ct);
        await Topology.DeclareQueueAsync(channel, queue, TEvent.RoutingKey, ct);

        var consumer = new AsyncEventingBasicConsumer(channel);
        consumer.ReceivedAsync += async (_, ea) =>
        {
            var messageId = ea.BasicProperties.MessageId ?? ea.DeliveryTag.ToString();

            // Join the trace that the publisher started (lecture 12.2).
            var parent = Telemetry.Extract(ea.BasicProperties);
            using var activity = Telemetry.Source.StartActivity(
                $"{queue} process", ActivityKind.Consumer, parent.ActivityContext);
            activity?.SetTag("messaging.system", "rabbitmq");
            activity?.SetTag("messaging.destination.name", queue);
            activity?.SetTag("messaging.message.id", messageId);

            for (var attempt = 1; attempt <= MaxAttempts; attempt++)
            {
                try
                {
                    var evt = JsonSerializer.Deserialize<TEvent>(ea.Body.Span, EventJson.Options)
                        ?? throw new InvalidOperationException("Empty message");

                    using var scope = scopes.CreateScope();
                    var handler = scope.ServiceProvider.GetRequiredService<IEventHandler<TEvent>>();
                    await handler.HandleAsync(evt, new MessageContext(messageId, typeof(TEvent).Name), ct);

                    // Ack only after the work is saved.
                    await channel.BasicAckAsync(ea.DeliveryTag, multiple: false, ct);
                    return;
                }
                catch (Exception ex) when (attempt < MaxAttempts && !ct.IsCancellationRequested)
                {
                    logger.LogWarning(ex, "Handling {MessageId} from {Queue} failed, attempt {Attempt}",
                        messageId, queue, attempt);
                    await Task.Delay(TimeSpan.FromMilliseconds(200 * attempt), ct);
                }
                catch (Exception ex)
                {
                    // Out of attempts: no requeue, so the dead-letter exchange moves it to <queue>.dlq.
                    logger.LogError(ex, "Message {MessageId} from {Queue} moved to the dead-letter queue",
                        messageId, queue);
                    activity?.SetStatus(ActivityStatusCode.Error, ex.Message);
                    await channel.BasicNackAsync(ea.DeliveryTag, multiple: false, requeue: false, ct);
                    return;
                }
            }
        };

        await channel.BasicConsumeAsync(queue, autoAck: false, consumer, ct);

        try
        {
            await Task.Delay(Timeout.Infinite, ct);
        }
        catch (OperationCanceledException)
        {
        }
    }

    public override async Task StopAsync(CancellationToken ct)
    {
        await base.StopAsync(ct);
        if (_channel is not null) await _channel.CloseAsync(ct);
    }
}

public static class MessagingExtensions
{
    // builder.AddEventConsumer<ReadingRecorded, ReadingRecordedHandler>("billing.readings");
    public static IHostApplicationBuilder AddEventConsumer<TEvent, THandler>(
        this IHostApplicationBuilder builder, string queue)
        where TEvent : IIntegrationEvent
        where THandler : class, IEventHandler<TEvent>
    {
        builder.Services.AddScoped<IEventHandler<TEvent>, THandler>();
        builder.Services.AddSingleton(new ConsumerOptions<TEvent>(queue));
        builder.Services.AddHostedService<EventConsumer<TEvent>>();
        return builder;
    }

    // RabbitMQ connection from Aspire, plus the publisher and outbox loop.
    public static IHostApplicationBuilder AddMessaging(this IHostApplicationBuilder builder)
    {
        builder.AddRabbitMQClient("messaging");
        builder.Services.AddSingleton<RabbitMqPublisher>();
        return builder;
    }

    public static IHostApplicationBuilder AddOutboxPublisher<TDb>(this IHostApplicationBuilder builder)
        where TDb : Microsoft.EntityFrameworkCore.DbContext, IHasOutbox
    {
        builder.Services.AddHostedService<OutboxPublisher<TDb>>();
        return builder;
    }
}
