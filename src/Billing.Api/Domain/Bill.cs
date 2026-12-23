namespace Billing.Api.Domain;

public enum BillStatus { Draft, Issued, Paid, Overdue }

public sealed record BillLine(string Description, decimal Kwh, Money Rate, Money Amount)
{
    private BillLine() : this("", 0, Money.Zero("USD"), Money.Zero("USD")) { }   // for EF Core
}

// The Bill aggregate. Its rules live here, not in the endpoints.
public sealed class Bill
{
    private Bill() { }   // for EF Core

    public Guid Id { get; private set; }
    public Guid CustomerId { get; private set; }
    public string CustomerEmail { get; private set; } = "";
    public string Period { get; private set; } = "";       // "2026-11"
    public BillStatus Status { get; private set; }
    public decimal UsageKwh { get; private set; }
    public List<BillLine> Lines { get; private set; } = [];
    public Money Total { get; private set; } = Money.Zero("USD");
    public DateTimeOffset? IssuedAt { get; private set; }
    public DateTimeOffset? PaidAt { get; private set; }

    public static Bill CreateDraft(Guid customerId, string customerEmail, string period) => new()
    {
        Id = Guid.CreateVersion7(),
        CustomerId = customerId,
        CustomerEmail = customerEmail,
        Period = period,
        Status = BillStatus.Draft,
    };

    // Readings add usage while the bill is still a draft.
    public void AddUsage(decimal kwh)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(kwh);
        if (Status != BillStatus.Draft)
            throw new InvalidOperationException("Usage can only be added to a draft bill.");
        UsageKwh += kwh;
    }

    // Draft -> Issued: price the usage with the tariff.
    public void Issue(TariffPlan plan, DateTimeOffset now)
    {
        if (Status != BillStatus.Draft)
            throw new InvalidOperationException("Only a draft bill can be issued.");

        Lines = [];
        var remaining = UsageKwh;
        var used = 0m;
        foreach (var tier in plan.Tiers)
        {
            if (remaining <= 0) break;
            var kwh = tier.Kwh is null ? remaining : Math.Min(remaining, tier.Kwh.Value);
            var rate = new Money(tier.Rate, plan.Currency);
            Lines.Add(new($"Energy {used:0.##}-{used + kwh:0.##} kWh", kwh, rate, rate.Multiply(kwh)));
            used += kwh;
            remaining -= kwh;
        }

        var fixedCharge = new Money(plan.FixedCharge, plan.Currency);
        Lines.Add(new("Fixed monthly charge", 0, fixedCharge, fixedCharge));

        Total = Lines.Aggregate(Money.Zero(plan.Currency), (sum, line) => sum.Add(line.Amount));
        Status = BillStatus.Issued;
        IssuedAt = now;
    }

    // Issued or Overdue -> Paid. Anything else is ignored, so duplicates are harmless.
    public bool MarkPaid(DateTimeOffset now)
    {
        if (Status is not (BillStatus.Issued or BillStatus.Overdue)) return false;
        Status = BillStatus.Paid;
        PaidAt = now;
        return true;
    }

    // Issued -> Overdue. Anything else is ignored.
    public bool MarkOverdue()
    {
        if (Status != BillStatus.Issued) return false;
        Status = BillStatus.Overdue;
        return true;
    }

    // A shortcut for tests: a bill for this usage, priced with this plan.
    public static Bill Calculate(TariffPlan plan, decimal kwh)
    {
        var bill = CreateDraft(Guid.Empty, "test@example.com", "test");
        bill.AddUsage(kwh);
        bill.Issue(plan, DateTimeOffset.UnixEpoch);
        return bill;
    }
}
