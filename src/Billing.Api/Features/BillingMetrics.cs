using System.Diagnostics.Metrics;

namespace Billing.Api.Features;

// Business numbers about VoltBill itself (section 12).
public sealed class BillingMetrics
{
    public BillingMetrics(IMeterFactory factory)
    {
        var meter = factory.Create("VoltBill.Billing");
        BillsIssued = meter.CreateCounter<long>(
            "voltbill.bills.issued");
        BillRunDuration = meter.CreateHistogram<double>(
            "voltbill.billrun.duration", unit: "s");
    }

    public Counter<long> BillsIssued { get; }
    public Histogram<double> BillRunDuration { get; }
}
