using Customers.Api.Data;
using Customers.Api.Features;
using Customers.Api.Grpc;
using Microsoft.EntityFrameworkCore;
using Scalar.AspNetCore;
using VoltBill.Messaging;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();                       // section 4

builder.Services.AddValidation();                   // section 3
builder.Services.AddProblemDetails();
builder.Services.AddOpenApi();

builder.AddNpgsqlDbContext<CustomersDbContext>("customersdb",
    configureDbContextOptions: o => o.UseAsyncSeeding(SeedData.SeedAsync));

builder.Services.AddGrpc();                         // section 6

builder.AddMessaging();                             // section 7
builder.AddOutboxPublisher<CustomersDbContext>();

var app = builder.Build();

app.MapOpenApi();              // /openapi/v1.json
app.MapScalarApiReference();   // /scalar

var customers = app.MapGroup("/customers")
    .WithTags("Customers");

customers.MapPost("/", RegisterCustomer.Handle);
customers.MapGet("/{id:guid}", GetCustomer.Handle);
customers.MapPut("/{id:guid}", UpdateCustomer.Handle);
customers.MapGet("/", ListCustomers.Handle);

app.MapGrpcService<CustomerLookupService>();

app.MapDefaultEndpoints();     // /health and /alive

// Create or update the database and add the seed data. Fine for a course;
// in production run migrations as a separate step.
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<CustomersDbContext>();
    await db.Database.MigrateAsync();
}

app.Run();
