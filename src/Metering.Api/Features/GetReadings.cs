using Metering.Api.Data;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

namespace Metering.Api.Features;

public static class GetReadings
{
    public static async Task<Results<Ok<ReadingResponse>, NotFound>> ById(
        Guid id, MeteringDbContext db, CancellationToken ct)
    {
        var r = await db.Readings.FindAsync([id], ct);
        return r is null ? TypedResults.NotFound() : TypedResults.Ok(RecordReading.ToResponse(r));
    }

    public static async Task<List<ReadingResponse>> ForMeter(
        string meterId, MeteringDbContext db, CancellationToken ct) =>
        await db.Readings
            .Where(r => r.MeterId == meterId)
            .OrderByDescending(r => r.TakenOn)
            .Select(r => new ReadingResponse(r.Id, r.MeterId, r.Value, r.Usage, r.TakenOn, r.Flagged))
            .ToListAsync(ct);

    public static async Task<List<ReadingResponse>> Flagged(
        MeteringDbContext db, CancellationToken ct) =>
        await db.Readings
            .Where(r => r.Flagged)
            .OrderByDescending(r => r.RecordedAt)
            .Select(r => new ReadingResponse(r.Id, r.MeterId, r.Value, r.Usage, r.TakenOn, r.Flagged))
            .ToListAsync(ct);
}
