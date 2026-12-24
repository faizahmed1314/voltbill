using Customers.Api.Data;
using Customers.Api.Features;
using Microsoft.EntityFrameworkCore;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddValidation();
builder.Services.AddProblemDetails();
builder.Services.AddOpenApi();

builder.Services.AddDbContext<CustomersDbContext>(o => o
    .UseNpgsql(builder.Configuration.GetConnectionString("customersdb"))
    .UseAsyncSeeding(SeedData.SeedAsync));

var app = builder.Build();

app.MapOpenApi();              // /openapi/v1.json
app.MapScalarApiReference();   // /scalar

var customers = app.MapGroup("/customers")
    .WithTags("Customers");

customers.MapPost("/", RegisterCustomer.Handle);
customers.MapGet("/{id:guid}", GetCustomer.Handle);
customers.MapPut("/{id:guid}", UpdateCustomer.Handle);
customers.MapGet("/", ListCustomers.Handle);

// Create or update the database and add the seed data. Fine for a course;
// in production run migrations as a separate step.
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<CustomersDbContext>();
    await db.Database.MigrateAsync();
}

app.Run();
