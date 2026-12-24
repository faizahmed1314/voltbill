using VoltBill.Messaging;
using VoltBill.Messaging.Contracts;

namespace Notifications.Api;

public sealed class BillIssuedHandler(Notifier notifier) : IEventHandler<BillIssued>
{
    public Task HandleAsync(BillIssued e, MessageContext ctx, CancellationToken ct) =>
        notifier.SendOnceAsync(ctx.MessageId, e.CustomerEmail,
            $"Your bill for {e.Period}", $"Your bill is {e.Amount:0.00} {e.Currency}.");
}

public sealed class PaymentSucceededHandler(Notifier notifier) : IEventHandler<PaymentSucceeded>
{
    public Task HandleAsync(PaymentSucceeded e, MessageContext ctx, CancellationToken ct) =>
        notifier.SendOnceAsync(ctx.MessageId, e.CustomerEmail,
            "Payment received", $"Thank you. We received {e.Amount:0.00} {e.Currency}.");
}

public sealed class PaymentFailedHandler(Notifier notifier) : IEventHandler<PaymentFailed>
{
    public Task HandleAsync(PaymentFailed e, MessageContext ctx, CancellationToken ct) =>
        notifier.SendOnceAsync(ctx.MessageId, e.CustomerEmail,
            "Your payment did not go through", $"Reason: {e.Reason}.");
}

public sealed class BillOverdueHandler(Notifier notifier) : IEventHandler<BillOverdue>
{
    public Task HandleAsync(BillOverdue e, MessageContext ctx, CancellationToken ct) =>
        notifier.SendOnceAsync(ctx.MessageId, e.CustomerEmail,
            "Reminder: your bill is overdue", $"Please pay {e.Amount:0.00} {e.Currency} at voltbill.example/pay.");
}
