# Section 14: a multi-stage Dockerfile for Billing.
# Build from the src folder:  docker build -f Billing.Api/Dockerfile -t voltbill/billing .
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY . .
RUN dotnet publish Billing.Api -c Release -o /app

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .
USER app
ENTRYPOINT ["dotnet", "Billing.Api.dll"]
