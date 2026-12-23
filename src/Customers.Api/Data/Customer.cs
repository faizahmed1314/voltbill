namespace Customers.Api.Data;

public sealed class Customer
{
    public Guid Id { get; set; }
    public required string Name { get; set; }
    public required string Email { get; set; }
    public required string MeterNumber { get; set; }
    public string PlanId { get; set; } = "residential";
    public string Currency { get; set; } = "USD";
    public DateTimeOffset CreatedAt { get; set; }
}
