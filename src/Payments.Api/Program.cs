using Microsoft.EntityFrameworkCore;
using Payments.Api.Data;
using Payments.Api.Features;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();

builder.Services.AddValidation();
builder.Services.AddProblemDetails();
builder.Services.AddOpenApi();

builder.AddNpgsqlDbContext<PaymentsDbContext>("paymentsdb");

var app = builder.Build();

app.MapOpenApi();
app.MapScalarApiReference();

var payments = app.MapGroup("/payments").WithTags("Payments");
payments.MapPost("/", PaymentEndpoints.Record);
payments.MapGet("/{id:guid}", PaymentEndpoints.Get);
payments.MapGet("/", PaymentEndpoints.ForBill);

app.MapDefaultEndpoints();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<PaymentsDbContext>();
    await db.Database.MigrateAsync();
}

app.Run();
