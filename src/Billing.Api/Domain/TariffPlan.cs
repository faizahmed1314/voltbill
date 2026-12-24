namespace Billing.Api.Domain;

// Kwh = how many kWh this tier covers. null = everything above the earlier tiers.
public sealed record TariffTier(decimal? Kwh, decimal Rate);

public sealed record TariffPlan(
    string Id, string Name, string Currency, decimal FixedCharge, List<TariffTier> Tiers)
{
    private TariffPlan() : this("", "", "USD", 0, []) { }   // for EF Core
}

public static class TariffPlans
{
    // First 100 kWh at 0.10, the next 200 at 0.14, the rest at 0.20, plus 5.00 a month.
    public static readonly TariffPlan Residential = new(
        "residential", "Residential", "USD", 5.00m,
        [new(100, 0.10m), new(200, 0.14m), new(null, 0.20m)]);

    public static readonly TariffPlan Business = new(
        "business", "Business", "USD", 20.00m,
        [new(1000, 0.12m), new(null, 0.16m)]);
}
