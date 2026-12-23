using Billing.Api.Data;
using Billing.Api.Features;
using Billing.Api.Messaging;
using Billing.Api.Tariffs;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Http.Resilience;
using Scalar.AspNetCore;
using VoltBill.Customers.Grpc;
using VoltBill.Messaging;
using VoltBill.Messaging.Contracts;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();

builder.Services.AddValidation();
builder.Services.AddProblemDetails();
builder.Services.AddOpenApi();
builder.Services.AddSingleton(TimeProvider.System);

// PostgreSQL and the Redis cache (section 5)
builder.AddNpgsqlDbContext<BillingDbContext>("billingdb",
    configureDbContextOptions: o => o.UseAsyncSeeding(SeedData.SeedAsync));
builder.AddRedisDistributedCache("cache");
builder.Services.AddHybridCache();      // uses Redis as its second level

builder.Services.AddScoped<TariffCache>();
builder.Services.AddScoped<BillRun>();
builder.Services.AddSingleton<BillingMetrics>();
builder.Services.AddHostedService<BillRunService>();

// gRPC client for Customers (section 6), with a token from Keycloak (section 10)
builder.Services.AddHttpClient("keycloak", c => c.BaseAddress = new Uri("https+http://keycloak"));
builder.Services.AddTransient<ClientCredentialsHandler>();
builder.Services
    .AddGrpcClient<CustomerLookup.CustomerLookupClient>(
        // https in development. Section 14: in Docker Compose there is no TLS, so the
        // AppHost points us at the HTTP/2-only "grpc" endpoint of Customers instead.
        o => o.Address = new Uri(builder.Configuration["Customers:GrpcAddress"] ?? "https://customers"))
    .AddHttpMessageHandler<ClientCredentialsHandler>();
builder.Services.AddScoped<TariffProvider>();

// Section 11: the circuit breaker normally needs 100 calls in 30 seconds before it
// can open. We lower that so we can watch it open in the chaos demo.
builder.Services.ConfigureAll<HttpStandardResilienceOptions>(
    o => o.CircuitBreaker.MinimumThroughput = 10);

// RabbitMQ (section 7)
builder.AddMessaging();
builder.AddOutboxPublisher<BillingDbContext>();
builder.AddEventConsumer<CustomerRegistered, CustomerRegisteredHandler>("billing.customers");
builder.AddEventConsumer<ReadingRecorded, ReadingRecordedHandler>("billing.readings");
builder.AddEventConsumer<PaymentSucceeded, PaymentSucceededHandler>("billing.payment-succeeded");
builder.AddEventConsumer<PaymentFailed, PaymentFailedHandler>("billing.payment-failed");

// Keycloak (section 10)
builder.Services.AddAuthentication()
    .AddKeycloakJwtBearer("keycloak", realm: "voltbill", o =>
    {
        o.Audience = "billing-api";
        o.MapInboundClaims = false;
        o.TokenValidationParameters.RoleClaimType = "roles";
        o.TokenValidationParameters.NameClaimType = "preferred_username";
        // Section 14: inside Docker Compose, Keycloak is plain HTTP on the private network.
        o.RequireHttpsMetadata = builder.Configuration.GetValue(
            "Keycloak:RequireHttpsMetadata", !builder.Environment.IsDevelopment());
    });
builder.Services.AddAuthorizationBuilder()
    .AddPolicy("read-bills", p => p.RequireRole("billing-reader"))
    .AddPolicy("admin", p => p.RequireRole("voltbill-admin"));

var app = builder.Build();

app.MapOpenApi();
app.MapScalarApiReference();

app.UseAuthentication();
app.UseAuthorization();

var bills = app.MapGroup("/bills").WithTags("Bills");
bills.MapGet("/{id:guid}", GetBill.Handle).RequireAuthorization("read-bills");
bills.MapGet("/", ListBills.Handle).RequireAuthorization("read-bills");
bills.MapGet("/latest", GetLatestBill.Handle).RequireAuthorization("read-bills");

app.MapPost("/bill-runs", StartBillRun.Handle).WithTags("Bill runs").RequireAuthorization("admin");

var tariffs = app.MapGroup("/tariffs").WithTags("Tariffs");
tariffs.MapGet("/{planId}", TariffEndpoints.Get).RequireAuthorization("read-bills");
tariffs.MapPut("/{planId}", TariffEndpoints.Update).RequireAuthorization("admin");

app.MapDefaultEndpoints();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<BillingDbContext>();
    await db.Database.MigrateAsync();
}

app.Run();

public partial class Program;
