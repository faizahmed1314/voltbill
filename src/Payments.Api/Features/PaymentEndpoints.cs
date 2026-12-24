using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Payments.Api.Data;

namespace Payments.Api.Features;

public sealed record RecordPaymentRequest(
    Guid BillId,
    [Range(0.01, 1_000_000)] decimal Amount,
    [Required, StringLength(3, MinimumLength = 3)] string Currency);

public sealed record PaymentResponse(
    Guid Id, Guid BillId, decimal Amount, string Currency, string Status, string? FailureReason)
{
    public static PaymentResponse From(Payment p) =>
        new(p.Id, p.BillId, p.Amount, p.Currency, p.Status.ToString(), p.FailureReason);
}

public static class PaymentEndpoints
{
    // The assignment endpoint from section 5: record a payment by hand.
    public static async Task<Created<PaymentResponse>> Record(
        RecordPaymentRequest request, PaymentsDbContext db, CancellationToken ct)
    {
        var payment = new Payment
        {
            Id = Guid.CreateVersion7(),
            BillId = request.BillId,
            Amount = request.Amount,
            Currency = request.Currency,
            Status = PaymentStatus.Succeeded,
            CreatedAt = DateTimeOffset.UtcNow,
        };
        db.Payments.Add(payment);
        await db.SaveChangesAsync(ct);
        return TypedResults.Created($"/payments/{payment.Id}", PaymentResponse.From(payment));
    }

    public static async Task<Results<Ok<PaymentResponse>, NotFound>> Get(
        Guid id, PaymentsDbContext db, CancellationToken ct)
    {
        var p = await db.Payments.FindAsync([id], ct);
        return p is null ? TypedResults.NotFound() : TypedResults.Ok(PaymentResponse.From(p));
    }

    public static async Task<List<PaymentResponse>> ForBill(
        Guid billId, PaymentsDbContext db, CancellationToken ct) =>
        (await db.Payments.Where(p => p.BillId == billId).OrderBy(p => p.CreatedAt).ToListAsync(ct))
            .Select(PaymentResponse.From).ToList();
}
