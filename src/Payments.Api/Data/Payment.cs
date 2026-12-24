namespace Payments.Api.Data;

public enum PaymentStatus { Succeeded, Failed }

public sealed class Payment
{
    public Guid Id { get; set; }
    public Guid BillId { get; set; }
    public decimal Amount { get; set; }
    public required string Currency { get; set; }
    public PaymentStatus Status { get; set; }
    public string? FailureReason { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}
