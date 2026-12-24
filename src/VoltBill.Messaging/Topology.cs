using RabbitMQ.Client;

namespace VoltBill.Messaging;

// Exchanges and queues. Declaring is idempotent: running it twice is fine.
public static class Topology
{
    public const string Exchange = "voltbill";
    public const string DeadLetterExchange = "voltbill.dlx";

    public static async Task DeclareExchangesAsync(IChannel channel, CancellationToken ct = default)
    {
        await channel.ExchangeDeclareAsync(Exchange, ExchangeType.Topic, durable: true, cancellationToken: ct);
        await channel.ExchangeDeclareAsync(DeadLetterExchange, ExchangeType.Direct, durable: true, cancellationToken: ct);
    }

    // A queue, its dead-letter queue, and the binding to one routing key.
    public static async Task DeclareQueueAsync(
        IChannel channel, string queue, string routingKey, CancellationToken ct = default)
    {
        await DeclareExchangesAsync(channel, ct);

        var deadLetterQueue = $"{queue}.dlq";
        await channel.QueueDeclareAsync(deadLetterQueue,
            durable: true, exclusive: false, autoDelete: false, cancellationToken: ct);
        await channel.QueueBindAsync(deadLetterQueue, DeadLetterExchange, routingKey: queue, cancellationToken: ct);

        await channel.QueueDeclareAsync(queue,
            durable: true, exclusive: false, autoDelete: false,
            arguments: new Dictionary<string, object?>
            {
                ["x-dead-letter-exchange"] = DeadLetterExchange,
                ["x-dead-letter-routing-key"] = queue
            },
            cancellationToken: ct);
        await channel.QueueBindAsync(queue, Exchange, routingKey, cancellationToken: ct);
    }
}
