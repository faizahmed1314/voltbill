# VoltBill

The reference code for the course "ASP.NET Core Microservices with .NET 10 and Aspire".
This is the code at the end of **section 3: First service: Customers with minimal APIs**.

So far: Customers with PostgreSQL.

## Run it

You need the .NET 10 SDK and Docker. Start PostgreSQL first:

```bash
dotnet dev-certs https --trust
docker run -d --name voltbill-postgres -e POSTGRES_PASSWORD=postgres -p 5432:5432 postgres:18.6
cd src/Customers.Api
dotnet run --launch-profile https
```

Open https://localhost:7204/scalar to try the API, or send the requests in `voltbill.http`.

The password is only for your own machine. In section 4, Aspire starts PostgreSQL for us,
so you can then remove this container: `docker rm -f voltbill-postgres`.
