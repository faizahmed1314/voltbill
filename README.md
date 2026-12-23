# VoltBill

The reference code for the course "ASP.NET Core Microservices with .NET 10 and Aspire 13".
VoltBill is a utility billing platform: Customers, Metering, Billing, Payments and
Notifications behind a YARP gateway, with PostgreSQL, Redis, RabbitMQ and Keycloak.

## Run it

You need the .NET 10 SDK and Docker.

```bash
dotnet dev-certs https --trust
cd src/VoltBill.AppHost
dotnet user-secrets set "Parameters:pg-password" "choose-a-password"
dotnet user-secrets set "Parameters:billing-worker-secret" "choose-a-secret"
dotnet run
```

Open the Aspire dashboard link printed in the terminal.

Test users in Keycloak: `alice` / `alice` (admin, meter reader, billing reader) and `bob` / `bob` (no roles).

## Test it

```bash
dotnet test --project tests/Billing.Tests
dotnet test --project tests/VoltBill.EndToEndTests
```

## Deploy it with Docker Compose

```bash
aspire publish --project src/VoltBill.AppHost -o deploy
```

Then build the images, fill in `deploy/.env` and run `docker compose up -d` (section 14).
