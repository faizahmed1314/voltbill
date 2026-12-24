var builder = DistributedApplication.CreateBuilder(args);

// The password comes from user secrets (see the README).
var pgPassword = builder.AddParameter("pg-password", secret: true);

// Infrastructure
var postgres = builder.AddPostgres("postgres", password: pgPassword)
    .WithDataVolume();
var customersDb = postgres.AddDatabase("customersdb");
var meteringDb = postgres.AddDatabase("meteringdb");
var billingDb = postgres.AddDatabase("billingdb");
var paymentsDb = postgres.AddDatabase("paymentsdb");

var cache = builder.AddRedis("cache");

// Services
var customers = builder.AddDotnetProject("customers", "../Customers.Api/Customers.Api.csproj")
    .WithReference(customersDb).WaitFor(customersDb);

builder.AddDotnetProject("metering", "../Metering.Api/Metering.Api.csproj")
    .WithReference(meteringDb).WaitFor(meteringDb);

builder.AddDotnetProject("billing", "../Billing.Api/Billing.Api.csproj")
    .WithReference(billingDb).WaitFor(billingDb)
    .WithReference(cache).WaitFor(cache)
    .WithReference(customers);

builder.AddDotnetProject("payments", "../Payments.Api/Payments.Api.csproj")
    .WithReference(paymentsDb).WaitFor(paymentsDb);

builder.Build().Run();
