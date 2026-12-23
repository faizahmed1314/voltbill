namespace Payments.Api.Features;

public sealed record ChargeResult(bool Succeeded, string? Reason);

// Pretends to be a card payment provider. Any email with "+decline" in it is declined,
// so we can show the failure path on purpose (section 8).
public sealed class FakePaymentProvider
{
    public async Task<ChargeResult> ChargeAsync(string customerEmail, decimal amount, CancellationToken ct)
    {
        await Task.Delay(TimeSpan.FromMilliseconds(Random.Shared.Next(50, 300)), ct);

        if (amount <= 0) return new(false, "invalid-amount");
        if (customerEmail.Contains("+decline", StringComparison.OrdinalIgnoreCase))
            return new(false, "card-declined");

        return new(true, null);
    }
}
