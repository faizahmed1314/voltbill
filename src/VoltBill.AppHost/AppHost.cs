var builder = DistributedApplication.CreateBuilder(args);

// The password comes from user secrets (see the README).
var pgPassword = builder.AddParameter("pg-password", secret: true);

// Infrastructure
var postgres = builder.AddPostgres("postgres", password: pgPassword)
    .WithDataVolume();
var customersDb = postgres.AddDatabase("customersdb");

// Services
builder.AddDotnetProject("customers", "../Customers.Api/Customers.Api.csproj")
    .WithReference(customersDb).WaitFor(customersDb);

builder.Build().Run();
