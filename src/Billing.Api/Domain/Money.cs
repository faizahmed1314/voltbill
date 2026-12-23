namespace Billing.Api.Domain;

// An amount and its currency, always together. You cannot add dollars to euros.
public sealed record Money(decimal Amount, string Currency)
{
    public static Money Zero(string currency) => new(0m, currency);

    public Money Add(Money other)
    {
        if (other.Currency != Currency)
            throw new InvalidOperationException($"Cannot add {other.Currency} to {Currency}.");
        return new(Amount + other.Amount, Currency);
    }

    public Money Multiply(decimal factor) =>
        new(decimal.Round(Amount * factor, 2, MidpointRounding.AwayFromZero), Currency);

    public override string ToString() => $"{Amount:0.00} {Currency}";
}
