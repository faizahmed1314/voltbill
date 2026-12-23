using Customers.Api.Data;
using Microsoft.EntityFrameworkCore;

namespace Customers.Api.Features;

public static class ListCustomers
{
    public static async Task<List<CustomerResponse>> Handle(
        CustomersDbContext db, CancellationToken ct, int page = 1, int pageSize = 20)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 100);

        return await db.Customers
            .OrderBy(c => c.Name)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(c => new CustomerResponse(c.Id, c.Name, c.Email, c.MeterNumber, c.PlanId, c.Currency))
            .ToListAsync(ct);
    }
}
