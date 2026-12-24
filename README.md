# VoltBill

The reference code for the course "ASP.NET Core Microservices with .NET 10 and Aspire".
This is the code at the end of **section 7: Asynchronous messaging with RabbitMQ**.

So far: Customers, Metering, Billing and Payments with PostgreSQL, Redis and RabbitMQ.

## Run it

You need the .NET 10 SDK, Docker and the Aspire CLI.

```bash
dotnet tool install -g aspire.cli --version 17.0.2
dotnet dev-certs https --trust
cd src/VoltBill.AppHost
dotnet user-secrets set "Parameters:pg-password" "choose-a-password"
dotnet run
```

Open the Aspire dashboard link printed in the terminal.
Then send the requests in `voltbill.http`.
