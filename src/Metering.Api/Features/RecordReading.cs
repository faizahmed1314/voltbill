using System.ComponentModel.DataAnnotations;
using Metering.Api.Data;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using VoltBill.Messaging;
using VoltBill.Messaging.Contracts;

namespace Metering.Api.Features;

// Kwh is the number shown on the meter. TakenOn defaults to today.
public sealed record RecordReadingRequest(
    [Required, MaxLength(50)] string MeterId,
    [Range(0, 10_000_000)] decimal Kwh,
    DateOnly? TakenOn);

public sealed record ReadingResponse(
    Guid Id, string MeterId, decimal Value, decimal Usage, DateOnly TakenOn, bool Flagged);

public static class RecordReading
{
    public static async Task<Results<Created<ReadingResponse>, ValidationProblem>> Handle(
        RecordReadingRequest request, MeteringDbContext db, TimeProvider clock, CancellationToken ct)
    {
        var today = DateOnly.FromDateTime(clock.GetUtcNow().UtcDateTime);
        var takenOn = request.TakenOn ?? today;

        // Rule 1: clocks drift, people mistype. No readings from the future.
        if (takenOn > today)
            return Invalid("TakenOn", "A reading cannot be dated in the future.");

        var previous = await db.Readings
            .Where(r => r.MeterId == request.MeterId)
            .OrderByDescending(r => r.Value)
            .Select(r => new { r.Value, r.Usage })
            .Take(12)
            .ToListAsync(ct);

        var last = previous.FirstOrDefault()?.Value ?? 0m;   // a new meter starts at zero

        // Rule 2: a meter only counts up.
        if (request.Kwh < last)
            return Invalid("Kwh", $"The meter showed {last} kWh last time. A reading cannot go down.");

        var usage = request.Kwh - last;

        // Rule 3: ten times the usual usage might be real, so save it and flag it.
        var average = previous.Count >= 3 ? previous.Average(r => r.Usage) : 0m;
        var flagged = average > 0 && usage > average * 10;

        var reading = new Reading
        {
            Id = Guid.CreateVersion7(),
            MeterId = request.MeterId,
            Value = request.Kwh,
            Usage = usage,
            TakenOn = takenOn,
            Flagged = flagged,
            RecordedAt = clock.GetUtcNow(),
        };

        var evt = new ReadingRecorded(reading.Id, reading.MeterId, reading.Usage, reading.TakenOn);

        db.Readings.Add(reading);
        db.Outbox.Add(OutboxMessage.From(evt));
        await db.SaveChangesAsync(ct); // one transaction

        return TypedResults.Created($"/readings/{reading.Id}", ToResponse(reading));
    }

    internal static ReadingResponse ToResponse(Reading r) =>
        new(r.Id, r.MeterId, r.Value, r.Usage, r.TakenOn, r.Flagged);

    private static ValidationProblem Invalid(string field, string error) =>
        TypedResults.ValidationProblem(new Dictionary<string, string[]> { [field] = [error] });
}
