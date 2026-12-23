using Microsoft.EntityFrameworkCore;
using Payments.Api.Data;
using Payments.Api.Features;
using VoltBill.Messaging;
using VoltBill.Messaging.Contracts;

namespace Payments.Api.Messaging;

// A bill was issued: charge the customer and say how it went.
public sealed class BillIssuedHandler(
    PaymentsDbContext db,
    FakePaymentProvider provider,
    PaymentsMetrics metrics,
    ILogger<BillIssuedHandler> logger) : IEventHandler<BillIssued>
{
    public async Task HandleAsync(BillIssued evt, MessageContext context, CancellationToken ct)
    {
        if (await db.Inbox.AnyAsync(m => m.Id == context.MessageId, ct))
            return; // seen it: never charge twice

        var result = await provider.ChargeAsync(evt.CustomerEmail, evt.Amount, ct);

        var payment = new Payment
        {
            Id = Guid.CreateVersion7(),
            BillId = evt.BillId,
            Amount = evt.Amount,
            Currency = evt.Currency,
            Status = result.Succeeded ? PaymentStatus.Succeeded : PaymentStatus.Failed,
            FailureReason = result.Reason,
            CreatedAt = DateTimeOffset.UtcNow,
        };
        db.Payments.Add(payment);

        if (result.Succeeded)
        {
            db.Outbox.Add(OutboxMessage.From(new PaymentSucceeded(
                payment.Id, evt.BillId, evt.CustomerEmail, evt.Amount, evt.Currency)));
        }
        else
        {
            metrics.PaymentsFailed.Add(1, new KeyValuePair<string, object?>("reason", result.Reason));
            logger.LogWarning("Payment for bill {BillId} failed: {Reason}", evt.BillId, result.Reason);
            db.Outbox.Add(OutboxMessage.From(new PaymentFailed(
                payment.Id, evt.BillId, evt.CustomerEmail, result.Reason!)));
        }

        db.Inbox.Add(new InboxMessage(context.MessageId));
        await db.SaveChangesAsync(ct);
    }
}
