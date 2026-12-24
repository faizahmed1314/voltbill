using System.Collections.Concurrent;
using System.Net.Http.Headers;
using Aspire.Hosting;

namespace VoltBill.EndToEndTests;

public class ReadingToBillTests
{
    // The first run also downloads the container images, so start the AppHost once before this test.
    private static readonly TimeSpan StartupTimeout = TimeSpan.FromMinutes(10);

    [Fact]
    public async Task A_320_kWh_reading_becomes_a_47_dollar_bill()
    {
        var ct = TestContext.Current.CancellationToken;

        // Start the real AppHost: every container and every service.
        var appHost = await DistributedApplicationTestingBuilder
            .CreateAsync<Projects.VoltBill_AppHost>(ct);
        await using var app = await appHost.BuildAsync(ct);

        // StartAsync waits until every container is healthy. Without a time limit,
        // one unhealthy container would keep this test waiting forever.
        using var startup = CancellationTokenSource.CreateLinkedTokenSource(ct);
        startup.CancelAfter(StartupTimeout);

        // Remember the last state of every resource, so a timeout can say what was not ready.
        var states = new ConcurrentDictionary<string, string>();
        _ = Task.Run(async () =>
        {
            await foreach (var e in app.ResourceNotifications.WatchAsync(startup.Token))
                states[e.Resource.Name] = $"{e.Snapshot.State?.Text ?? "Unknown"}, {e.Snapshot.HealthStatus?.ToString() ?? "no health status"}";
        }, ct);

        try
        {
            await app.StartAsync(startup.Token).WaitAsync(startup.Token);
            foreach (var name in new[] { "customers", "metering", "billing", "payments" })
                await app.ResourceNotifications.WaitForResourceHealthyAsync(name, startup.Token);
        }
        catch (OperationCanceledException) when (startup.IsCancellationRequested && !ct.IsCancellationRequested)
        {
            var report = string.Join("\n", states.OrderBy(s => s.Key).Select(s => $"  {s.Key}: {s.Value}"));
            throw new TimeoutException($"VoltBill did not start in {StartupTimeout.TotalMinutes} minutes.\n{report}");
        }

        // Sign in as the test user alice (section 10).
        var token = await GetTokenAsync(app, ct);
        var customers = Client(app, "customers", token);
        var metering = Client(app, "metering", token);
        var billing = Client(app, "billing", token);

        // A new customer, so the test can run again and again.
        var meterId = $"M-{Guid.NewGuid():N}"[..12];
        (await customers.PostAsJsonAsync("/customers",
            new { name = "End To End", email = $"{meterId}@example.com", meterNumber = meterId }, ct))
            .EnsureSuccessStatusCode();

        // Billing hears about the customer through RabbitMQ, so wait for that first.
        await Eventually(async () =>
        {
            var res = await metering.PostAsJsonAsync("/readings", new { meterId, kWh = 320 }, ct);
            return res.IsSuccessStatusCode ? true : (bool?)null;
        }, ct);

        // The usage reaches Billing through RabbitMQ too. Run the bill run until the bill is there.
        var bill = await Eventually(async () =>
        {
            await billing.PostAsJsonAsync("/bill-runs", new { }, ct);
            var res = await billing.GetAsync($"/bills/latest?meterId={meterId}", ct);
            return res.IsSuccessStatusCode ? await res.Content.ReadFromJsonAsync<BillDto>(ct) : null;
        }, ct);

        Assert.Equal(47.00m, bill!.Total);
    }

    private sealed record BillDto(Guid Id, string Status, decimal Total);

    // Retries a check every second for up to 60 seconds, because events arrive a moment later.
    private static async Task<T> Eventually<T>(Func<Task<T?>> check, CancellationToken ct)
    {
        var deadline = DateTime.UtcNow.AddSeconds(60);
        while (true)
        {
            var result = await check();
            if (result is not null) return result;
            if (DateTime.UtcNow > deadline) throw new TimeoutException("The check never passed.");
            await Task.Delay(TimeSpan.FromSeconds(1), ct);
        }
    }

    private static HttpClient Client(DistributedApplication app, string resource, string token)
    {
        var http = app.CreateHttpClient(resource, "https");
        http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return http;
    }

    private static async Task<string> GetTokenAsync(DistributedApplication app, CancellationToken ct)
    {
        var keycloak = app.CreateHttpClient("keycloak");
        var res = await keycloak.PostAsync("/realms/voltbill/protocol/openid-connect/token",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["grant_type"] = "password",
                ["client_id"] = "voltbill-dev",
                ["username"] = "alice",
                ["password"] = "alice",
            }), ct);
        res.EnsureSuccessStatusCode();
        var body = await res.Content.ReadFromJsonAsync<Dictionary<string, object>>(ct);
        return body!["access_token"].ToString()!;
    }
}
