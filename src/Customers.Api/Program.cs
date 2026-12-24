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

builder.Services.AddAuthentication()                // section 10
    .AddKeycloakJwtBearer("keycloak", realm: "voltbill", o =>
    {
        o.Audience = "customers-api";
        o.MapInboundClaims = false;
        o.TokenValidationParameters.RoleClaimType = "roles";
        o.TokenValidationParameters.NameClaimType = "preferred_username";
        o.RequireHttpsMetadata = !builder.Environment.IsDevelopment();
    });
builder.Services.AddAuthorizationBuilder()
    .AddPolicy("manage-customers", p => p.RequireRole("voltbill-admin"))
    .AddPolicy("read-tariffs", p => p.RequireRole("tariff-reader"));

var app = builder.Build();

// Chaos switches for section 11. Development only.
// Flip them in appsettings.Development.json while the app runs; the file is re-read on save.
//   "Chaos": { "Slow": true }   half the requests wait 15 seconds
//   "Chaos": { "Down": true }   every request fails at once with 503
if (app.Environment.IsDevelopment())
{
    app.Use(async (ctx, next) =>
    {
        var chaos = app.Configuration.GetSection("Chaos");
        if (chaos.GetValue<bool>("Down"))
        {
            ctx.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
            return;
        }
        if (chaos.GetValue<bool>("Slow") && Random.Shared.NextDouble() < 0.5)
            await Task.Delay(TimeSpan.FromSeconds(15), ctx.RequestAborted);
        await next();
    });
}

app.MapOpenApi();              // /openapi/v1.json
app.MapScalarApiReference();   // /scalar

app.UseAuthentication();
app.UseAuthorization();

var customers = app.MapGroup("/customers")
    .WithTags("Customers")
    .RequireAuthorization("manage-customers");

customers.MapPost("/", RegisterCustomer.Handle);
customers.MapGet("/{id:guid}", GetCustomer.Handle);
customers.MapPut("/{id:guid}", UpdateCustomer.Handle);
customers.MapGet("/", ListCustomers.Handle);

app.MapGrpcService<CustomerLookupService>()
    .RequireAuthorization("read-tariffs");

app.MapDefaultEndpoints();     // /health and /alive

// Create or update the database and add the seed data. Fine for a course;
// in production run migrations as a separate step.
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<CustomersDbContext>();
    await db.Database.MigrateAsync();
}

app.Run();

public partial class Program;
