using Microsoft.EntityFrameworkCore;
using Payments.Api.Data;
using Payments.Api.Features;
using Payments.Api.Messaging;
using Scalar.AspNetCore;
using VoltBill.Messaging;
using VoltBill.Messaging.Contracts;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();

builder.Services.AddValidation();
builder.Services.AddProblemDetails();
builder.Services.AddOpenApi();

builder.AddNpgsqlDbContext<PaymentsDbContext>("paymentsdb");

builder.Services.AddSingleton<FakePaymentProvider>();
builder.Services.AddSingleton<PaymentsMetrics>();

builder.AddMessaging();
builder.AddOutboxPublisher<PaymentsDbContext>();
builder.AddEventConsumer<BillIssued, BillIssuedHandler>("payments.bills");

builder.Services.AddAuthentication()
    .AddKeycloakJwtBearer("keycloak", realm: "voltbill", o =>
    {
        o.Audience = "payments-api";
        o.MapInboundClaims = false;
        o.TokenValidationParameters.RoleClaimType = "roles";
        o.TokenValidationParameters.NameClaimType = "preferred_username";
        // Section 14: inside Docker Compose, Keycloak is plain HTTP on the private network.
        o.RequireHttpsMetadata = builder.Configuration.GetValue(
            "Keycloak:RequireHttpsMetadata", !builder.Environment.IsDevelopment());
    });
builder.Services.AddAuthorizationBuilder()
    .AddPolicy("read-payments", p => p.RequireRole("billing-reader"))
    .AddPolicy("admin", p => p.RequireRole("voltbill-admin"));

var app = builder.Build();

app.MapOpenApi();
app.MapScalarApiReference();

app.UseAuthentication();
app.UseAuthorization();

var payments = app.MapGroup("/payments").WithTags("Payments");
payments.MapPost("/", PaymentEndpoints.Record).RequireAuthorization("admin");
payments.MapGet("/{id:guid}", PaymentEndpoints.Get).RequireAuthorization("read-payments");
payments.MapGet("/", PaymentEndpoints.ForBill).RequireAuthorization("read-payments");

app.MapDefaultEndpoints();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<PaymentsDbContext>();
    await db.Database.MigrateAsync();
}

app.Run();
