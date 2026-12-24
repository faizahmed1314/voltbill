var builder = DistributedApplication.CreateBuilder(args);

// Secrets come from user secrets (see the README).
var pgPassword = builder.AddParameter("pg-password", secret: true);
var billingWorkerSecret = builder.AddParameter("billing-worker-secret", secret: true);

// Infrastructure
var postgres = builder.AddPostgres("postgres", password: pgPassword)
    .WithDataVolume();
var customersDb = postgres.AddDatabase("customersdb");
var meteringDb = postgres.AddDatabase("meteringdb");
var billingDb = postgres.AddDatabase("billingdb");
var paymentsDb = postgres.AddDatabase("paymentsdb");

var cache = builder.AddRedis("cache");

var rabbit = builder.AddRabbitMQ("messaging")
    .WithManagementPlugin();

var keycloak = builder.AddKeycloak("keycloak", 8080)
    .WithDataVolume()
    .WithRealmImport("./Realms")
    .WithEnvironment("BILLING_WORKER_SECRET", billingWorkerSecret);

// Services
var customers = builder.AddDotnetProject("customers", "../Customers.Api/Customers.Api.csproj")
    .WithReference(customersDb).WaitFor(customersDb)
    .WithReference(rabbit).WaitFor(rabbit)
    .WithReference(keycloak).WaitFor(keycloak);

var metering = builder.AddDotnetProject("metering", "../Metering.Api/Metering.Api.csproj")
    .WithReference(meteringDb).WaitFor(meteringDb)
    .WithReference(rabbit).WaitFor(rabbit)
    .WithReference(keycloak).WaitFor(keycloak);

var billing = builder.AddDotnetProject("billing", "../Billing.Api/Billing.Api.csproj")
    .WithReference(billingDb).WaitFor(billingDb)
    .WithReference(cache).WaitFor(cache)
    .WithReference(rabbit).WaitFor(rabbit)
    .WithReference(keycloak).WaitFor(keycloak)
    .WithReference(customers)
    .WithEnvironment("Keycloak__ClientSecret", billingWorkerSecret);

var payments = builder.AddDotnetProject("payments", "../Payments.Api/Payments.Api.csproj")
    .WithReference(paymentsDb).WaitFor(paymentsDb)
    .WithReference(rabbit).WaitFor(rabbit)
    .WithReference(keycloak).WaitFor(keycloak);

builder.AddDotnetProject("notifications", "../Notifications.Api/Notifications.Api.csproj")
    .WithReference(cache).WaitFor(cache)
    .WithReference(rabbit).WaitFor(rabbit);

builder.AddDotnetProject("gateway", "../Gateway/Gateway.csproj")
    .WithReference(customers)
    .WithReference(metering)
    .WithReference(billing)
    .WithReference(payments)
    .WithReference(keycloak).WaitFor(keycloak)
    .WithExternalHttpEndpoints();

builder.Build().Run();
