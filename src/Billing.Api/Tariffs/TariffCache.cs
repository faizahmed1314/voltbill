using Billing.Api.Data;
using Billing.Api.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Hybrid;

namespace Billing.Api.Tariffs;

// Cache-aside: look in the cache first, on a miss read PostgreSQL and keep it for 10 minutes.
public sealed class TariffCache(HybridCache cache, BillingDbContext db)
{
    public async Task<TariffPlan?> GetAsync(string planId, CancellationToken ct = default)
    {
        var plan = await cache.GetOrCreateAsync(
            $"tariff:{planId}",
            ct => LoadFromDb(planId, ct),
            new() { Expiration = TimeSpan.FromMinutes(10) },
            cancellationToken: ct);
        return plan;
    }

    // Editing a tariff removes its key at once, so nobody bills with an old price.
    public ValueTask RemoveAsync(string planId, CancellationToken ct = default) =>
        cache.RemoveAsync($"tariff:{planId}", ct);

    private async ValueTask<TariffPlan?> LoadFromDb(string planId, CancellationToken ct) =>
        await db.Tariffs.AsNoTracking().FirstOrDefaultAsync(t => t.Id == planId, ct);
}
