using Billing.Api.Data;
using Billing.Api.Domain;
using Billing.Api.Tariffs;
using Microsoft.EntityFrameworkCore;

namespace Billing.Api.Features;

// Issues every draft bill of one period.
public sealed class BillRun(
    BillingDbContext db,
    TariffCache tariffs,
    TimeProvider clock,
    ILogger<BillRun> logger)
{
    public async Task<int> RunAsync(string period, CancellationToken ct)
    {
        var issued = 0;

        var drafts = await db.Bills
            .Where(b => b.Period == period && b.Status == BillStatus.Draft)
            .ToListAsync(ct);

        logger.LogInformation("Bill run for {Period} found {Count} draft bills", period, drafts.Count);

        foreach (var bill in drafts)
        {
            try
            {
                // Everyone is on the residential plan for now. Section 6 asks Customers for the real one.
                var plan = await tariffs.GetAsync("residential", ct)
                    ?? throw new InvalidOperationException("Unknown tariff residential");

                bill.Issue(plan, clock.GetUtcNow());
                await db.SaveChangesAsync(ct);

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

        return issued;
    }
}
