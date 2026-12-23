using Customers.Api.Data;

namespace Customers.Api.Features;

public sealed record CustomerResponse(
    Guid Id, string Name, string Email, string MeterNumber, string PlanId, string Currency)
{
    public static CustomerResponse From(Customer c) =>
        new(c.Id, c.Name, c.Email, c.MeterNumber, c.PlanId, c.Currency);
}
