namespace Billing.Api.Domain;

// Billing's own copy of what it needs to know about a customer.
// It arrives with the CustomerRegistered event (section 7).
public sealed class Account
{
    public Guid CustomerId { get; set; }
    public required string MeterId { get; set; }
    public required string Email { get; set; }
}
