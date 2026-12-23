using System.Diagnostics;
using System.Text;
using OpenTelemetry;
using OpenTelemetry.Context.Propagation;
using RabbitMQ.Client;

namespace VoltBill.Messaging;

// Carries the trace context through RabbitMQ by hand (lecture 12.2).
public static class Telemetry
{
    public static readonly ActivitySource Source = new("VoltBill.Messaging");

    private static TextMapPropagator Propagator => Propagators.DefaultTextMapPropagator;

    // Publisher side: write traceparent into the message headers.
    public static void Inject(BasicProperties props)
    {
        props.Headers ??= new Dictionary<string, object?>();
        var ctx = new PropagationContext(Activity.Current?.Context ?? default, Baggage.Current);
        Propagator.Inject(ctx, props, (p, key, value) => p.Headers![key] = value);
    }

    // Consumer side: read traceparent back out of the headers.
    public static PropagationContext Extract(IReadOnlyBasicProperties props) =>
        Propagator.Extract(default, props, (p, key) =>
            p.Headers?.TryGetValue(key, out var v) == true && v is byte[] bytes
                ? [Encoding.UTF8.GetString(bytes)]
                : []);
}
