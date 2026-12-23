using System.Diagnostics;
using Billing.Api.Data;
using Billing.Api.Domain;
using Billing.Api.Tariffs;
using Microsoft.EntityFrameworkCore;
using VoltBill.Messaging;
using VoltBill.Messaging.Contracts;

namespace Billing.Api.Features;

// Issues every draft bill of one period.
public sealed class BillRun(
    BillingDbContext db,
    TariffProvider tariffProvider,
    TariffCache tariffs,
    BillingMetrics metrics,
    TimeProvider clock,
    ILogger<BillRun> logger)
{
    public async Task<int> RunAsync(string period, CancellationToken ct)
    {
        var started = Stopwatch.GetTimestamp();
        var runId = Guid.CreateVersion7();
        var issued = 0;

        // A scope adds BillRunId to every log line written inside it.
        using (logger.BeginScope(new Dictionary<string, object> { ["BillRunId"] = runId }))
        {
            var drafts = await db.Bills
                .Where(b => b.Period == period && b.Status == BillStatus.Draft)
                .ToListAsync(ct);

            logger.LogInformation("Bill run for {Period} found {Count} draft bills", period, drafts.Count);

            foreach (var bill in drafts)
            {
                try
                {
                    // Which plan is the customer on? Ask Customers over gRPC.
                    var reply = await tariffProvider.GetPlanAsync(bill.CustomerId, ct);
                    var plan = await tariffs.GetAsync(reply?.PlanId ?? "residential", ct)
                        ?? throw new InvalidOperationException($"Unknown tariff {reply?.PlanId}");

                    bill.Issue(plan, clock.GetUtcNow());
                    db.Outbox.Add(OutboxMessage.From(new BillIssued(
                        bill.Id, bill.CustomerId, bill.CustomerEmail,
                        bill.Period, bill.Total.Amount, bill.Total.Currency)));
                    await db.SaveChangesAsync(ct);

                    metrics.BillsIssued.Add(1);
                    issued++;
                    logger.LogInformation(
                        "Bill {BillId} issued for {CustomerId}, total {Total}",
                        bill.Id, bill.CustomerId, bill.Total);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    // One customer's problem must not stop everyone else's bill.
                    // The bill stays a draft and the next run tries again.
                    logger.LogError(ex, "Could not issue bill {BillId} for {CustomerId}", bill.Id, bill.CustomerId);
                    db.ChangeTracker.Clear();
                }
            }
        }

        metrics.BillRunDuration.Record(Stopwatch.GetElapsedTime(started).TotalSeconds);
        return issued;
    }
}
