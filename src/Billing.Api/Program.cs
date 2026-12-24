using Billing.Api.Data;
using Billing.Api.Features;
using Billing.Api.Messaging;
using Billing.Api.Tariffs;
using Microsoft.EntityFrameworkCore;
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
builder.Services.AddHostedService<BillRunService>();

// gRPC client for Customers (section 6)
builder.Services
    .AddGrpcClient<CustomerLookup.CustomerLookupClient>(
        o => o.Address = new Uri("https://customers"));
builder.Services.AddScoped<TariffProvider>();

// RabbitMQ (section 7)
builder.AddMessaging();
builder.AddOutboxPublisher<BillingDbContext>();
builder.AddEventConsumer<CustomerRegistered, CustomerRegisteredHandler>("billing.customers");
builder.AddEventConsumer<ReadingRecorded, ReadingRecordedHandler>("billing.readings");
builder.AddEventConsumer<PaymentSucceeded, PaymentSucceededHandler>("billing.payment-succeeded");
builder.AddEventConsumer<PaymentFailed, PaymentFailedHandler>("billing.payment-failed");

var app = builder.Build();

app.MapOpenApi();
app.MapScalarApiReference();

var bills = app.MapGroup("/bills").WithTags("Bills");
bills.MapGet("/{id:guid}", GetBill.Handle);
bills.MapGet("/", ListBills.Handle);
bills.MapGet("/latest", GetLatestBill.Handle);

app.MapPost("/bill-runs", StartBillRun.Handle).WithTags("Bill runs");

var tariffs = app.MapGroup("/tariffs").WithTags("Tariffs");
tariffs.MapGet("/{planId}", TariffEndpoints.Get);
tariffs.MapPut("/{planId}", TariffEndpoints.Update);

app.MapDefaultEndpoints();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<BillingDbContext>();
    await db.Database.MigrateAsync();
}

app.Run();
