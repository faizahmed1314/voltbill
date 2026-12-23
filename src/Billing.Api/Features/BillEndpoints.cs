using Billing.Api.Data;
using Billing.Api.Domain;
using Billing.Api.Tariffs;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;

namespace Billing.Api.Features;

public sealed record BillLineResponse(string Description, decimal Kwh, decimal Rate, decimal Amount);

public sealed record BillResponse(
    Guid Id, Guid CustomerId, string Period, string Status,
    decimal UsageKwh, decimal Total, string Currency, List<BillLineResponse> Lines)
{
    public static BillResponse From(Bill b) => new(
        b.Id, b.CustomerId, b.Period, b.Status.ToString(), b.UsageKwh,
        b.Total.Amount, b.Total.Currency,
        b.Lines.Select(l => new BillLineResponse(l.Description, l.Kwh, l.Rate.Amount, l.Amount.Amount)).ToList());
}

public static class GetBill
{
    public static async Task<Results<Ok<BillResponse>, NotFound>> Handle(
        Guid id, BillingDbContext db, CancellationToken ct)
    {
        var bill = await db.Bills.AsNoTracking().FirstOrDefaultAsync(b => b.Id == id, ct);
        return bill is null ? TypedResults.NotFound() : TypedResults.Ok(BillResponse.From(bill));
    }
}

public static class ListBills
{
    public static async Task<List<BillResponse>> Handle(
        Guid customerId, BillingDbContext db, CancellationToken ct)
    {
        var bills = await db.Bills.AsNoTracking()
            .Where(b => b.CustomerId == customerId)
            .OrderByDescending(b => b.Period)
            .ToListAsync(ct);
        return bills.Select(BillResponse.From).ToList();
    }
}

public static class GetLatestBill
{
    // The newest issued bill for a meter. Used by the end-to-end test.
    public static async Task<Results<Ok<BillResponse>, NotFound>> Handle(
        string meterId, BillingDbContext db, CancellationToken ct)
    {
        var account = await db.Accounts.AsNoTracking().FirstOrDefaultAsync(a => a.MeterId == meterId, ct);
        if (account is null) return TypedResults.NotFound();

        var bill = await db.Bills.AsNoTracking()
            .Where(b => b.CustomerId == account.CustomerId && b.Status != BillStatus.Draft)
            .OrderByDescending(b => b.Period)
            .FirstOrDefaultAsync(ct);
        return bill is null ? TypedResults.NotFound() : TypedResults.Ok(BillResponse.From(bill));
    }
}

public sealed record StartBillRunRequest([RegularExpression(@"^\d{4}-\d{2}$")] string? Period);

public static class StartBillRun
{
    // Runs a bill run now, for demos and tests. Defaults to the current month.
    public static async Task<Ok<object>> Handle(
        StartBillRunRequest request, BillRun run, TimeProvider clock, CancellationToken ct)
    {
        var period = request.Period ?? Periods.Of(clock.GetUtcNow());
        var issued = await run.RunAsync(period, ct);
        return TypedResults.Ok<object>(new { period, issued });
    }
}

public sealed record UpdateTariffRequest([Range(0, 1000)] decimal FixedCharge, List<TariffTier> Tiers);

public static class TariffEndpoints
{
    public static async Task<Results<Ok<TariffPlan>, NotFound>> Get(
        string planId, TariffCache cache, CancellationToken ct)
    {
        var plan = await cache.GetAsync(planId, ct);
        return plan is null ? TypedResults.NotFound() : TypedResults.Ok(plan);
    }

    public static async Task<Results<Ok<TariffPlan>, NotFound>> Update(
        string planId, UpdateTariffRequest request, BillingDbContext db, TariffCache cache, CancellationToken ct)
    {
        var plan = await db.Tariffs.FirstOrDefaultAsync(t => t.Id == planId, ct);
        if (plan is null) return TypedResults.NotFound();

        var updated = plan with { FixedCharge = request.FixedCharge, Tiers = request.Tiers };
        db.Entry(plan).State = EntityState.Detached;
        db.Tariffs.Update(updated);
        await db.SaveChangesAsync(ct);

        await cache.RemoveAsync(planId, ct);   // remove on change
        return TypedResults.Ok(updated);
    }
}
