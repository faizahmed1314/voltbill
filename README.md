# VoltBill

The reference code for the course "ASP.NET Core Microservices with .NET 10 and Aspire".
VoltBill is a utility billing platform: Customers, Metering, Billing, Payments and
Notifications behind a YARP gateway, with PostgreSQL, Redis, RabbitMQ and Keycloak.

## Follow the course

Every build section has a Git tag with the code as it looks at the end of that section.

| Tag | Section |
|---|---|
| `section-03` | First service: Customers with minimal APIs |
| `section-04` | Running everything with Aspire |
| `section-05` | Metering, Billing and Payments |
| `section-06` | Synchronous calls with gRPC |
| `section-07` | Asynchronous messaging with RabbitMQ |
| `section-08` | The bill-payment flow |
| `section-09` | API gateway with YARP |
| `section-10` | Security with Keycloak |
| `section-11` | Resilience |
| `section-12` | Observability with OpenTelemetry |
| `section-13` | Testing microservices |
| `section-14` | Containers and deployment |

Stuck in section 7? Start from the end of section 6, on a branch of your own:

```bash
git checkout -b my-section-7 section-06
```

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
