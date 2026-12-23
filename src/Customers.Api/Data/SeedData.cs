using Microsoft.EntityFrameworkCore;
using VoltBill.Messaging;
using VoltBill.Messaging.Contracts;

namespace Customers.Api.Data;

// Test customers, added by UseAsyncSeeding when the database is migrated.
public static class SeedData
{
    public static readonly Guid AyeshaId = Guid.Parse("0195f1a2-0000-7000-8000-000000000001");
    public static readonly Guid TanvirId = Guid.Parse("0195f1a2-0000-7000-8000-000000000002");

    public static async Task SeedAsync(DbContext context, bool _, CancellationToken ct)
    {
        var db = (CustomersDbContext)context;
        if (await db.Customers.AnyAsync(ct)) return;

        Customer[] customers =
        [
            new() { Id = AyeshaId, Name = "Ayesha Rahman", Email = "ayesha@example.com", MeterNumber = "MTR-1042", CreatedAt = DateTimeOffset.UtcNow },
            new() { Id = TanvirId, Name = "Tanvir Hasan", Email = "tanvir+decline@example.com", MeterNumber = "MTR-2077", CreatedAt = DateTimeOffset.UtcNow },
        ];

        db.Customers.AddRange(customers);
        foreach (var c in customers)
            db.Outbox.Add(OutboxMessage.From(new CustomerRegistered(c.Id, c.Name, c.Email, c.MeterNumber)));

        await db.SaveChangesAsync(ct);
    }
}
