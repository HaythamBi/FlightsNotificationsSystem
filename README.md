# Flights Notifications System

[![Build](https://github.com/HaythamBi/FlightsNotificationsSystem/actions/workflows/build.yml/badge.svg?branch=master)](https://github.com/HaythamBi/FlightsNotificationsSystem/actions/workflows/build.yml)

An event-driven backend for tracking flight prices and notifying travelers when their target price is reached. Built as a compact engineering showcase with **.NET 10, ASP.NET Core, EF Core, SQL Server and Azure Service Bus**.

The project simulates flight-price observations and delivers notifications to a structured console log, so no commercial flight-data, email or push-notification provider is required.

## Architecture

```mermaid
flowchart LR
    Client["Demo client"] --> User["User API"]
    Client --> Alert["Alert API"]
    User --> DB[("SQL Server")]
    Alert --> DB
    Fetcher["Price fetcher"] --> Q1["flight-price-updates"]
    Q1 --> Checker["Price checker"]
    Checker --> DB
    Checker --> Q2["flight-alert-notifications"]
    Q2 --> Notification["Notification worker"]
    Notification --> Output["Console log"]
```

1. Register a traveler through the User API and create a price alert through the Alert API.
2. The price fetcher publishes a typed `FlightPriceUpdated` message to Service Bus.
3. The checker updates the last observed price, evaluates each matching alert and publishes an `AlertTriggered` message when the target is reached.
4. The notification worker consumes the alert message and writes a structured delivery log.

**Example:** For a target price of €150, the simulated €240 → €180 → €120 sequence triggers an alert at €120. Further observations at or below €150 do not trigger another notification until the price rises above the target.

### Engineering highlights

- Independent message producers and consumers with explicit, typed contracts.
- Scoped EF Core operations, validated API requests and cancellation-aware workers.
- Threshold tracking per alert, including replay and stale-observation protection.
- Explicit message completion, dead-lettering of invalid payloads and stable notification IDs on retries.
- Automated relational tests and container builds in GitHub Actions.

## Project structure

| Project | Responsibility |
| --- | --- |
| [UserManagement.API](FlightNotificationSystem.UserManagement.API/) | Traveler management |
| [AlertManagement.API](FlightNotificationSystem.AlertManagement.API/) | Flight price alert management |
| [PriceFetcher](FlightNotificationSystem.PriceFetcher/) | Deterministic demo price observations |
| [FlightPriceChangeChecker](FlightNotificationSystem.FlightPriceChangeChecker/) | Price persistence and threshold evaluation |
| [Notification](FlightNotificationSystem.Notification/) | Alert consumption and console delivery |
| [Data](FlightNotificationSystem.Data/) | EF Core models and SQL Server context |
| [Shared](FlightNotificationSystem.Shared/) | Service Bus message contracts |
| [Tests](FlightNotificationSystem.Tests/) | xUnit tests using SQLite and a recording publisher |

## Build and test

Install the .NET 10 SDK and run from the repository root:

```bash
dotnet restore FlightsNotificationsSystem.sln
dotnet build FlightsNotificationsSystem.sln --configuration Release --no-restore
dotnet test FlightsNotificationsSystem.sln --configuration Release --no-build --no-restore
```

The automated tests cover alert matching, threshold boundaries, duplicates, re-arming, stale observations, retry behavior, JSON contracts and API creation. CI runs the tests and builds Docker images for all five services, without requiring Azure or SQL Server credentials.

To build an individual container image from the repository root:

```bash
docker build -f FlightNotificationSystem.PriceFetcher/Dockerfile -t fns-price-fetcher .
```

## Run the local demo

The [smoke script](scripts/demo-smoke.sh) starts local SQL Server and the Azure Service Bus emulator, creates a demo user and alert, launches the five services and checks the resulting notification and alert state.

**Prerequisites:** .NET 10 SDK, Docker Compose, Bash, curl, Python 3 and OpenSSL for the password example. Ports 1433, 5672, 5300, 15042 and 15192 must be available. The infrastructure images are intended for compatible x64 hosts; Apple Silicon may require x86 emulation or access to an x64 machine.

Review the [Service Bus emulator license](https://github.com/Azure/azure-service-bus-emulator-installer/blob/main/EMULATOR_EULA.txt) and [SQL Server license](https://go.microsoft.com/fwlink/?LinkId=746388). If you agree to both:

```bash
export ACCEPT_EULA=Y
export MSSQL_SA_PASSWORD="FNSa1-$(openssl rand -hex 16)"
bash scripts/demo-smoke.sh
```

On success, the script reports that the notification worker received the matching alert and the API reports the target reached. It stops its application processes and prints the service log directory. When finished with the local infrastructure, run:

```bash
docker compose down
```

The live-emulator smoke test is optional and is not part of the credential-free CI checks.

### Manual API exploration

For individual service runs, use the configuration below and the local infrastructure defined in [compose.yaml](compose.yaml). Initialize a fresh demo database through the User API first (Development mode with `Demo__InitializeDatabase=true`). Start the Alert API, checker, notification worker and fetcher afterward. The smoke script contains the local emulator connection settings and startup sequence.

- [User API requests](FlightNotificationSystem.UserManagement.API/UserManagementApi.http)
- [Alert API requests](FlightNotificationSystem.AlertManagement.API/AlertManagementApi.http)

The default demo flight is `DEMO123`. If starting the applications with their local launch profiles, the sample HTTP files use ports 5042 and 5192; the smoke script uses separate ports 15042 and 15192 and generates a unique flight number.

### Configuration

Supply connection strings using environment variables or .NET user secrets. Tracked settings contain no real credentials; local secrets, environment files and generated archives are excluded by the repository ignore rules.

| Environment variable | Used by / default |
| --- | --- |
| `ConnectionStrings__DefaultConnection` | User API, Alert API, checker |
| `ServiceBus__ConnectionString` | Three workers |
| `ServiceBus__PriceUpdatesQueue` | Fetcher and checker: `flight-price-updates` |
| `ServiceBus__NotificationsQueue` | Checker and notification worker: `flight-alert-notifications` |
| `DemoFlight__FlightNumber` | Fetcher: `DEMO123` |
| `DemoFlight__Airline` | Fetcher: `Demo Airways` |
| `Demo__InitializeDatabase` | User API: opt-in, Development only |

## Scope and trade-offs

- The demo models one flight per flight number and prices in EUR; real itineraries and commercial data providers are outside its scope.
- One checker instance processes observations sequentially. Database writes and Service Bus sends are not atomic; stable notification IDs and broker duplicate detection reduce duplicates but do not guarantee exactly-once delivery.
- The APIs are unauthenticated and intended for isolated local development with synthetic traveler data.
- Schema initialization uses EF Core `EnsureCreated` against a fresh, disposable database. It is not a migration or production deployment mechanism.
