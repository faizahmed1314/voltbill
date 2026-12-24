var builder = DistributedApplication.CreateBuilder(args);

// Section 14: lets "aspire publish" write a docker-compose.yaml.
builder.AddDockerComposeEnvironment("voltbill");

// Secrets come from user secrets in development and from .env on a server.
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

var gateway = builder.AddDotnetProject("gateway", "../Gateway/Gateway.csproj")
    .WithReference(customers)
    .WithReference(metering)
    .WithReference(billing)
    .WithReference(payments)
    .WithReference(keycloak).WaitFor(keycloak)
    .WithExternalHttpEndpoints();

// Section 14: the few things that change when the AppHost becomes a docker-compose.yaml.
// None of this runs during "dotnet run".
if (builder.ExecutionContext.IsPublishMode)
{
    // The address people use to reach the server, for example http://my-server:8000
    var publicUrl = builder.AddParameter("public-url");

    // Keycloak runs in production mode. Tokens must say they come from the public
    // address, while the services still talk to it inside the Docker network.
    keycloak
        .WithEnvironment("KC_HOSTNAME", publicUrl)
        .WithEnvironment("KC_HOSTNAME_BACKCHANNEL_DYNAMIC", "true")
        .WithEnvironment("KC_HTTP_ENABLED", "true");

    // No TLS inside the Docker network, so the services may read Keycloak over HTTP.
    foreach (var service in new[] { customers, metering, billing, payments, gateway })
        service.WithEnvironment("Keycloak__RequireHttpsMetadata", "false");

    // gRPC needs its own HTTP/2-only port when there is no TLS.
    customers.WithHttpEndpoint(name: "grpc", env: "GRPC_PORT");
    billing.WithEnvironment("Customers__GrpcAddress", "http://_grpc.customers");

    // Only the gateway is reachable from outside, on port 8000.
    gateway.PublishAsDockerComposeService((_, service) =>
        service.Ports = ["8000:${GATEWAY_PORT}"]);
}

builder.Build().Run();
