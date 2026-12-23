namespace Billing.Api.Domain;

public static class Periods
{
    public static string Of(DateOnly date) => $"{date.Year:0000}-{date.Month:00}";
    public static string Of(DateTimeOffset time) => Of(DateOnly.FromDateTime(time.UtcDateTime));

    public static string Next(string period)
    {
        var date = DateOnly.ParseExact(period + "-01", "yyyy-MM-dd");
        return Of(date.AddMonths(1));
    }

    public static string Previous(string period)
    {
        var date = DateOnly.ParseExact(period + "-01", "yyyy-MM-dd");
        return Of(date.AddMonths(-1));
    }
}
