# Flights Notifications System

A .NET proof-of-concept for flight-price monitoring and user notifications. The solution separates user and alert APIs, price fetching, change checking, and notification handling.

> **Current status:** engineering stabilization. The price source, checker queue and notification delivery are placeholders. The end-to-end flight-alert pipeline is not yet implemented; do not use production queues or expose these APIs publicly.

## Build

Install the .NET 10 SDK (see `global.json`). From the repository root:

```bash
dotnet restore FlightsNotificationsSystem.sln
dotnet build FlightsNotificationsSystem.sln --configuration Release --no-restore
```

The solution includes five executables and two libraries:

| Project (prefix `FlightNotificationSystem.`) | Responsibility | Dependencies |
| --- | --- | --- |
| UserManagement.API | User endpoints | Data |
| AlertManagement.API | Alert endpoints | Data |
| PriceFetcher | Sample price publisher | Shared |
| FlightPriceChangeChecker | Price comparison worker | Data, Shared |
| Notification | Notification-processing worker | Shared |
| Data | EF Core SQL Server model | — |
| Shared | Message contract | — |

## Runtime configuration

Builds require no SQL Server or Azure credentials. Running the services requires additional configuration. Supply values through environment variables or .NET user secrets; never commit credentials.

| Key (environment variable syntax) | Applies to |
| --- | --- |
| `ConnectionStrings__DefaultConnection` | UserManagement.API, AlertManagement.API, FlightPriceChangeChecker |
| `ServiceBus__ConnectionString` | PriceFetcher, FlightPriceChangeChecker, Notification |
| `ServiceBus__FlightPriceChangeQueue` | PriceFetcher, FlightPriceChangeChecker, Notification (default: `flight-price-change-queue`) |

Run a configured service in development, for example:

```bash
dotnet run --project FlightNotificationSystem.UserManagement.API
```

SQL Server schema creation, database migrations, broker topology and seeded demo data are not included yet. Use an isolated development database and a non-production Service Bus queue. There is no real flight-price provider or notification delivery in this milestone.

## Containers

Build from the repository root so each Dockerfile can copy its project references:

```bash
docker build -f FlightNotificationSystem.PriceFetcher/Dockerfile -t fns-price-fetcher .
```

The other four executables have their own Dockerfiles, also using .NET 10. Provide the required environment variables at runtime, not as build arguments.

## Next milestones

- Implement a coherent broker-backed flight-price and alert-notification workflow.
- Address data model, message contracts, idempotency, retries, and failure recovery.
- Add automated tests, API hardening, observability and a reproducible local demo.
