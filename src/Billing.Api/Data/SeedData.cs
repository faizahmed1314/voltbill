using Billing.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace Billing.Api.Data;

// Tariff plans, plus two demo accounts with a draft bill for last month,
// so we can see a real bill before events exist (section 5).
public static class SeedData
{
    // The same ids as the test customers in Customers.Api.
    public static readonly Guid AyeshaId = Guid.Parse("0195f1a2-0000-7000-8000-000000000001");
    public static readonly Guid TanvirId = Guid.Parse("0195f1a2-0000-7000-8000-000000000002");

    public static async Task SeedAsync(DbContext context, bool _, CancellationToken ct)
    {
        var db = (BillingDbContext)context;
        if (await db.Tariffs.AnyAsync(ct)) return;

        db.Tariffs.AddRange(TariffPlans.Residential, TariffPlans.Business);

        db.Accounts.AddRange(
            new Account { CustomerId = AyeshaId, MeterId = "MTR-1042", Email = "ayesha@example.com" },
            new Account { CustomerId = TanvirId, MeterId = "MTR-2077", Email = "tanvir+decline@example.com" });

        var lastMonth = Periods.Previous(Periods.Of(DateTimeOffset.UtcNow));

        var ayesha = Bill.CreateDraft(AyeshaId, "ayesha@example.com", lastMonth);
        ayesha.AddUsage(320);
        var tanvir = Bill.CreateDraft(TanvirId, "tanvir+decline@example.com", lastMonth);
        tanvir.AddUsage(80);
        db.Bills.AddRange(ayesha, tanvir);

        await db.SaveChangesAsync(ct);
    }
}
