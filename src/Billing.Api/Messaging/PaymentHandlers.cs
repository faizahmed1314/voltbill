using Billing.Api.Data;
using Microsoft.EntityFrameworkCore;
using VoltBill.Messaging;
using VoltBill.Messaging.Contracts;

namespace Billing.Api.Messaging;

// PaymentSucceeded: the bill is Paid.
public sealed class PaymentSucceededHandler(BillingDbContext db, TimeProvider clock)
    : IEventHandler<PaymentSucceeded>
{
    public async Task HandleAsync(PaymentSucceeded evt, MessageContext context, CancellationToken ct)
    {
        if (await db.Inbox.AnyAsync(m => m.Id == context.MessageId, ct)) return;

        var bill = await db.Bills.FindAsync([evt.BillId], ct)
            ?? throw new InvalidOperationException($"Unknown bill {evt.BillId}");
        bill.MarkPaid(clock.GetUtcNow());   // ignored if it does not fit the state

        db.Inbox.Add(new InboxMessage(context.MessageId));
        await db.SaveChangesAsync(ct);
    }
}

// PaymentFailed: the bill is Overdue, and we tell everyone with BillOverdue.
public sealed class PaymentFailedHandler(BillingDbContext db) : IEventHandler<PaymentFailed>
{
    public async Task HandleAsync(PaymentFailed evt, MessageContext context, CancellationToken ct)
    {
        if (await db.Inbox.AnyAsync(m => m.Id == context.MessageId, ct)) return;

        var bill = await db.Bills.FindAsync([evt.BillId], ct)
            ?? throw new InvalidOperationException($"Unknown bill {evt.BillId}");

        if (bill.MarkOverdue())
        {
            db.Outbox.Add(OutboxMessage.From(new BillOverdue(
                bill.Id, bill.CustomerId, bill.CustomerEmail, bill.Total.Amount, bill.Total.Currency)));
        }

        db.Inbox.Add(new InboxMessage(context.MessageId));
        await db.SaveChangesAsync(ct);   // state change, event and inbox: one transaction
    }
}
