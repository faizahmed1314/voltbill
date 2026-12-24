using Metering.Api.Data;
using Metering.Api.Features;
using Microsoft.EntityFrameworkCore;
using Scalar.AspNetCore;
using VoltBill.Messaging;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();

builder.Services.AddValidation();
builder.Services.AddProblemDetails();
builder.Services.AddOpenApi();
builder.Services.AddSingleton(TimeProvider.System);

builder.AddNpgsqlDbContext<MeteringDbContext>("meteringdb");

builder.AddMessaging();                             // section 7
builder.AddOutboxPublisher<MeteringDbContext>();

var app = builder.Build();

app.MapOpenApi();
app.MapScalarApiReference();

var readings = app.MapGroup("/readings")
    .WithTags("Readings");

readings.MapPost("/", RecordReading.Handle);
readings.MapGet("/{id:guid}", GetReadings.ById);
readings.MapGet("/", GetReadings.ForMeter);
readings.MapGet("/flagged", GetReadings.Flagged);

app.MapDefaultEndpoints();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<MeteringDbContext>();
    await db.Database.MigrateAsync();
}

app.Run();
