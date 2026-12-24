using Billing.Api.Domain;

namespace Billing.Tests;

public class BillTests
{
    public static TheoryData<int, decimal> Cases => new()
    {
        { 80, 13.00m },
        { 320, 47.00m },
    };

    [Theory, MemberData(nameof(Cases))]
    public void Total_follows_the_tariff(int kWh, decimal total)
    {
        var bill = Bill.Calculate(TariffPlans.Residential, kWh);
        Assert.Equal(total, bill.Total.Amount);
    }

    [Fact]
    public void Negative_reading_is_rejected() =>
        Assert.Throws<ArgumentOutOfRangeException>(
            () => Bill.Calculate(TariffPlans.Residential, -5));

    [Fact]
    public void A_paid_bill_ignores_a_late_payment_failure()
    {
        var bill = Bill.Calculate(TariffPlans.Residential, 320);

        Assert.True(bill.MarkPaid(DateTimeOffset.UtcNow));
        Assert.False(bill.MarkOverdue());          // does not fit the state: ignored
        Assert.Equal(BillStatus.Paid, bill.Status);
    }

    [Fact]
    public void An_overdue_bill_can_still_be_paid()
    {
        var bill = Bill.Calculate(TariffPlans.Residential, 320);

        Assert.True(bill.MarkOverdue());
        Assert.True(bill.MarkPaid(DateTimeOffset.UtcNow));
        Assert.Equal(BillStatus.Paid, bill.Status);
    }
}

public class MoneyTests
{
    [Fact]
    public void Dollars_and_euros_do_not_add_up() =>
        Assert.Throws<InvalidOperationException>(
            () => new Money(10, "USD").Add(new Money(10, "EUR")));
}
