using Billing.Api.Data;
using Billing.Api.Domain;
using Microsoft.EntityFrameworkCore;
using VoltBill.Messaging;
using VoltBill.Messaging.Contracts;

namespace Billing.Api.Messaging;

// Keeps Billing's own copy of the customer: who they are and which meter they have.
public sealed class CustomerRegisteredHandler(BillingDbContext db) : IEventHandler<CustomerRegistered>
{
    public async Task HandleAsync(CustomerRegistered evt, MessageContext context, CancellationToken ct)
    {
        if (await db.Inbox.AnyAsync(m => m.Id == context.MessageId, ct))
            return; // seen it: ack and do nothing

        if (!await db.Accounts.AnyAsync(a => a.CustomerId == evt.CustomerId, ct))
        {
            db.Accounts.Add(new Account
            {
                CustomerId = evt.CustomerId,
                MeterId = evt.MeterNumber,
                Email = evt.Email,
            });
        }

        db.Inbox.Add(new InboxMessage(context.MessageId));
        await db.SaveChangesAsync(ct); // same transaction
    }
}
