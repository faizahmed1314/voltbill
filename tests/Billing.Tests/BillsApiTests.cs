using System.Net;
using System.Net.Http.Json;
using Billing.Api.Data;
using Billing.Api.Domain;
using Billing.Api.Features;
using Microsoft.Extensions.DependencyInjection;
using VoltBill.Messaging;
using VoltBill.Messaging.Contracts;

namespace Billing.Tests;

public class BillsApi(BillingApiFactory api)
    : IClassFixture<BillingApiFactory>
{
    [Fact]
    public async Task Get_bill()
    {
        // Arrange: a real bill in the real database.
        var bill = Bill.Calculate(TariffPlans.Residential, 320);
        using (var scope = api.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<BillingDbContext>();
            db.Bills.Add(bill);
            await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        }

        var http = api.CreateClient();
        var res = await http.GetAsync($"/bills/{bill.Id}", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        var body = await res.Content.ReadFromJsonAsync<BillResponse>(TestContext.Current.CancellationToken);
        Assert.Equal(47.00m, body!.Total);
    }

    [Fact]
    public async Task Unknown_bill_is_404()
    {
        var http = api.CreateClient();
        var res = await http.GetAsync($"/bills/{Guid.NewGuid()}", TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.NotFound, res.StatusCode);
    }

    [Fact]
    public async Task The_same_reading_twice_is_counted_once()
    {
        var ct = TestContext.Current.CancellationToken;
        var customerId = Guid.NewGuid();
        var meterId = $"MTR-{customerId:N}"[..20];

        using (var scope = api.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<BillingDbContext>();
            db.Accounts.Add(new Account { CustomerId = customerId, MeterId = meterId, Email = "x@example.com" });
            await db.SaveChangesAsync(ct);
        }

        var reading = new ReadingRecorded(Guid.NewGuid(), meterId, 120, new DateOnly(2026, 11, 30));
        var message = new MessageContext("message-1-" + customerId, nameof(ReadingRecorded));

        // Deliver the same message twice, as RabbitMQ sometimes will.
        for (var i = 0; i < 2; i++)
        {
            using var scope = api.Services.CreateScope();
            var handler = scope.ServiceProvider.GetRequiredService<IEventHandler<ReadingRecorded>>();
            await handler.HandleAsync(reading, message, ct);
        }

        using (var scope = api.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<BillingDbContext>();
            var bill = db.Bills.Single(b => b.CustomerId == customerId);
            Assert.Equal(120m, bill.UsageKwh);   // added once, not twice
        }
    }
}
