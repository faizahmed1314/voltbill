using System.Diagnostics;
using System.Text.Json;
using RabbitMQ.Client;

namespace VoltBill.Messaging;

// Publishes one message to the voltbill exchange and waits for the broker's confirm.
public sealed class RabbitMqPublisher(IConnection connection) : IAsyncDisposable
{
    private readonly SemaphoreSlim _lock = new(1, 1); // a channel is not thread-safe
    private IChannel? _channel;

    // Lecture 7.3: publish an event straight away.
    public Task PublishAsync<TEvent>(TEvent evt, string messageId, CancellationToken ct = default)
        where TEvent : IIntegrationEvent =>
        PublishAsync(typeof(TEvent).Name, TEvent.RoutingKey, messageId,
            JsonSerializer.SerializeToUtf8Bytes(evt, EventJson.Options), ct);

    public async Task PublishAsync(
        string type, string routingKey, string messageId, ReadOnlyMemory<byte> body, CancellationToken ct = default)
    {
        await _lock.WaitAsync(ct);
        try
        {
            if (_channel is null || _channel.IsClosed)
            {
                // Publisher confirms: BasicPublishAsync only returns once RabbitMQ has the message.
                _channel = await connection.CreateChannelAsync(
                    new CreateChannelOptions(
                        publisherConfirmationsEnabled: true,
                        publisherConfirmationTrackingEnabled: true),
                    ct);
                await Topology.DeclareExchangesAsync(_channel, ct);
            }

            using var activity = Telemetry.Source.StartActivity($"{routingKey} publish", ActivityKind.Producer);
            activity?.SetTag("messaging.system", "rabbitmq");
            activity?.SetTag("messaging.destination.name", Topology.Exchange);
            activity?.SetTag("messaging.rabbitmq.destination.routing_key", routingKey);
            activity?.SetTag("messaging.message.id", messageId);

            var props = new BasicProperties
            {
                Persistent = true,          // survives a broker restart
                MessageId = messageId,      // lets consumers spot repeats
                Type = type,
                ContentType = "application/json",
            };
            Telemetry.Inject(props);

            // mandatory: true = fail if no queue is bound for this routing key yet.
            await _channel.BasicPublishAsync(Topology.Exchange, routingKey,
                mandatory: true, props, body, ct);
        }
        finally
        {
            _lock.Release();
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_channel is not null) await _channel.DisposeAsync();
    }
}
