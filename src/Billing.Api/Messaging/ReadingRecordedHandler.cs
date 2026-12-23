using Billing.Api.Data;
using Billing.Api.Domain;
using Microsoft.EntityFrameworkCore;
using VoltBill.Messaging;
using VoltBill.Messaging.Contracts;

namespace Billing.Api.Messaging;

// Adds the usage from a reading to the customer's draft bill for that month.
public sealed class ReadingRecordedHandler(
    BillingDbContext db,
    ILogger<ReadingRecordedHandler> logger) : IEventHandler<ReadingRecorded>
{
    public async Task HandleAsync(ReadingRecorded evt, MessageContext context, CancellationToken ct)
    {
        if (await db.Inbox.AnyAsync(m => m.Id == context.MessageId, ct))
            return; // seen it: ack and do nothing

        // A reading for a meter we do not know is a poison message: it ends in the DLQ.
        var account = await db.Accounts.FirstOrDefaultAsync(a => a.MeterId == evt.MeterId, ct)
            ?? throw new InvalidOperationException($"No account for meter {evt.MeterId}");

        // Find this month's draft. If that month is already billed, the usage goes on the next bill.
        var period = Periods.Of(evt.TakenOn);
        Bill? bill;
        while (true)
        {
            bill = await db.Bills.FirstOrDefaultAsync(
                b => b.CustomerId == account.CustomerId && b.Period == period, ct);
            if (bill is null || bill.Status == BillStatus.Draft) break;
            period = Periods.Next(period);
        }

        if (bill is null)
        {
            bill = Bill.CreateDraft(account.CustomerId, account.Email, period);
            db.Bills.Add(bill);
        }

        bill.AddUsage(evt.Kwh);
        logger.LogInformation("Added {Kwh} kWh to bill {BillId} for {Period}", evt.Kwh, bill.Id, period);

        db.Inbox.Add(new InboxMessage(context.MessageId));
        await db.SaveChangesAsync(ct); // same transaction
    }
}
