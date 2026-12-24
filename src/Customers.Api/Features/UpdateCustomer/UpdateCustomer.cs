using System.ComponentModel.DataAnnotations;
using Customers.Api.Data;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Customers.Api.Features;

public sealed record UpdateCustomerRequest(
    [Required, MaxLength(100)] string Name,
    [Required, EmailAddress] string Email,
    [Required, RegularExpression("^(residential|business)$")] string PlanId);

public static class UpdateCustomer
{
    public static async Task<Results<Ok<CustomerResponse>, NotFound>> Handle(
        Guid id, UpdateCustomerRequest request, CustomersDbContext db, CancellationToken ct)
    {
        var customer = await db.Customers.FindAsync([id], ct);
        if (customer is null) return TypedResults.NotFound();

        customer.Name = request.Name;
        customer.Email = request.Email;
        customer.PlanId = request.PlanId;
        await db.SaveChangesAsync(ct);

        return TypedResults.Ok(CustomerResponse.From(customer));
    }
}
