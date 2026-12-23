using System.Diagnostics.Metrics;

namespace Payments.Api.Features;

public sealed class PaymentsMetrics
{
    public PaymentsMetrics(IMeterFactory factory)
    {
        var meter = factory.Create("VoltBill.Payments");
        PaymentsFailed = meter.CreateCounter<long>("voltbill.payments.failed");
    }

    // Tagged with the reason, so the dashboard can split "card-declined" from the rest.
    public Counter<long> PaymentsFailed { get; }
}
