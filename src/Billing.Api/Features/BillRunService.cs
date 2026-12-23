using Billing.Api.Domain;

namespace Billing.Api.Features;

// Wakes up every hour. On the last day of the month it issues that month's bills.
public sealed class BillRunService(
    IServiceScopeFactory scopes,
    TimeProvider clock,
    ILogger<BillRunService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromHours(1));
        while (await timer.WaitForNextTickAsync(ct))
        {
            try
            {
                await RunIfMonthEnd(ct);
            }
            catch (Exception ex) when (!ct.IsCancellationRequested)
            {
                logger.LogError(ex, "Scheduled bill run failed");
            }
        }
    }

    private async Task RunIfMonthEnd(CancellationToken ct)
    {
        var today = DateOnly.FromDateTime(clock.GetUtcNow().UtcDateTime);
        if (today.AddDays(1).Month == today.Month) return;   // not the last day yet

        using var scope = scopes.CreateScope();
        var run = scope.ServiceProvider.GetRequiredService<BillRun>();
        await run.RunAsync(Periods.Of(today), ct);
    }
}
