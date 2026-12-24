using Customers.Api.Data;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Customers.Api.Features;

public static class GetCustomer
{
    public static async Task<Results<Ok<CustomerResponse>, NotFound>> Handle(
        Guid id, CustomersDbContext db, CancellationToken ct)
    {
        var customer = await db.Customers.FindAsync([id], ct);
        return customer is null
            ? TypedResults.NotFound()
            : TypedResults.Ok(CustomerResponse.From(customer));
    }
}
