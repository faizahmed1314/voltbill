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

builder.Services.AddAuthentication()                // section 10
    .AddKeycloakJwtBearer("keycloak", realm: "voltbill", o =>
    {
        o.Audience = "metering-api";
        o.MapInboundClaims = false;
        o.TokenValidationParameters.RoleClaimType = "roles";
        o.TokenValidationParameters.NameClaimType = "preferred_username";
        // Section 14: inside Docker Compose, Keycloak is plain HTTP on the private network.
        o.RequireHttpsMetadata = builder.Configuration.GetValue(
            "Keycloak:RequireHttpsMetadata", !builder.Environment.IsDevelopment());
    });
builder.Services.AddAuthorizationBuilder()
    .AddPolicy("record-readings", p => p.RequireRole("meter-reader"));

var app = builder.Build();

app.MapOpenApi();
app.MapScalarApiReference();

app.UseAuthentication();
app.UseAuthorization();

var readings = app.MapGroup("/readings")
    .WithTags("Readings")
    .RequireAuthorization("record-readings");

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
