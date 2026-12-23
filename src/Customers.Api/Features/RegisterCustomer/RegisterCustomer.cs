using System.ComponentModel.DataAnnotations;
using Customers.Api.Data;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using VoltBill.Messaging;
using VoltBill.Messaging.Contracts;

namespace Customers.Api.Features;

public sealed record RegisterCustomerRequest(
    [Required, MaxLength(100)] string Name,
    [Required, EmailAddress] string Email,
    [Required] string MeterNumber);

public static class RegisterCustomer
{
    public static async Task<Results<Created<CustomerResponse>, Conflict<string>>> Handle(
        RegisterCustomerRequest request, CustomersDbContext db, CancellationToken ct)
    {
        if (await db.Customers.AnyAsync(c => c.Email == request.Email || c.MeterNumber == request.MeterNumber, ct))
            return TypedResults.Conflict("A customer with this email or meter number already exists.");

        var customer = new Customer
        {
            Id = Guid.CreateVersion7(),
            Name = request.Name,
            Email = request.Email,
            MeterNumber = request.MeterNumber,
            CreatedAt = DateTimeOffset.UtcNow,
        };

        db.Customers.Add(customer);
        // Section 7: the event is saved in the same transaction as the customer.
        db.Outbox.Add(OutboxMessage.From(new CustomerRegistered(
            customer.Id, customer.Name, customer.Email, customer.MeterNumber)));
        await db.SaveChangesAsync(ct);

        return TypedResults.Created($"/customers/{customer.Id}", CustomerResponse.From(customer));
    }
}
