# VoltBill

The reference code for the course "ASP.NET Core Microservices with .NET 10 and Aspire".
This is the code at the end of **section 13: Testing microservices**.

So far: Customers, Metering, Billing, Payments and Notifications behind a YARP gateway, with PostgreSQL, Redis, RabbitMQ and Keycloak.

## Run it

You need the .NET 10 SDK, Docker and the Aspire CLI.

```bash
dotnet tool install -g aspire.cli --version 17.0.2
dotnet dev-certs https --trust
cd src/VoltBill.AppHost
dotnet user-secrets set "Parameters:pg-password" "choose-a-password"
dotnet user-secrets set "Parameters:billing-worker-secret" "choose-a-secret"
dotnet run
```

Open the Aspire dashboard link printed in the terminal.
Then send the requests in `voltbill.http`.

Test users in Keycloak: `alice` / `alice` (admin, meter reader, billing reader) and `bob` / `bob` (no roles).

## Test it

```bash
dotnet test --project tests/Billing.Tests
dotnet test --project tests/VoltBill.EndToEndTests
```
