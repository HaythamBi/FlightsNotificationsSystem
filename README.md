# Flights Notifications System

A compact .NET 10 showcase of asynchronous backend services: register a traveler, configure a flight-price alert, process price observations and publish a notification when the price reaches the target.

The project demonstrates ASP.NET Core, EF Core, SQL Server, Azure Service Bus, background services, message contracts, cancellation and automated testing. It deliberately uses a deterministic price feed and a console notification sink rather than paid flight data or an email/push provider.

## How it works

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
    Notification --> Output["Structured console log"]
```

- **Price fetcher** publishes typed `FlightPriceUpdated` observations for a demo flight (EUR 240, 180, 120, 240).
- **Price checker** uses the alert's flight number and user ID, updates the last observed price, and publishes typed `AlertTriggered` messages.
- **Notification worker** consumes only triggered alerts and logs the delivery event.
- A target is reached when price is less than or equal to the threshold. Each alert notifies once while below target, re-arms above target, and can match on its first subsequent observation after registration or editing.
- Invalid messages are dead-lettered; duplicate or older observations do not roll back state. Each consumer acknowledges a message only after handling it.

## Build and test

Install the .NET 10 SDK.

```bash
dotnet restore FlightsNotificationsSystem.sln
dotnet build FlightsNotificationsSystem.sln --configuration Release --no-restore
dotnet test FlightsNotificationsSystem.sln --configuration Release --no-build
```

The test project uses xUnit and an in-memory SQLite relational database with a recording publisher. Tests cover correct matching, boundary prices, repeat observations, re-arming, stale observations, new alerts at unchanged prices, failed publication and retry IDs, JSON contracts, and API creation behavior. GitHub Actions also builds each service's Docker image. No external credentials are needed for these checks.

## Run the local demo

The optional smoke script starts SQL Server and the Azure Service Bus emulator, creates a demo user and alert, runs the five applications locally, and verifies the notification and alert state. It requires Docker Compose, the .NET 10 SDK, Bash, curl and Python 3; ports 1433, 5672, 5300, 15042 and 15192 must be free. SQL Server and emulator containers are intended for compatible x64 hosts; Apple Silicon may require x86 emulation or an x64 machine.

Review the [Service Bus emulator license](https://github.com/Azure/azure-service-bus-emulator-installer/blob/main/EMULATOR_EULA.txt) and [SQL Server license](https://go.microsoft.com/fwlink/?LinkId=746388). If you agree to both, opt in explicitly:

```bash
export ACCEPT_EULA=Y
export MSSQL_SA_PASSWORD="FNSa1-$(openssl rand -hex 16)"
bash scripts/demo-smoke.sh
```

The script exits once the matching notification is logged (normally after about 20 seconds of price observations) and stops its application processes. It leaves local infrastructure running; use `docker compose down` when you no longer need it. The SQL database is a disposable demo database, not a production schema or upgrade path.

To run services manually instead, start `docker compose up -d`, wait until `http://localhost:5300/health` succeeds, configure the environment below, and start the User API first with `Demo__InitializeDatabase=true` in Development to create an empty schema. Start the Alert API, checker, notification worker and fetcher in separate terminals. The included `.http` files show sample user/alert requests. Set a target of EUR 150 for `DEMO123` to see an alert when the quote reaches EUR 120.

## Configuration

Provide connection strings through environment variables or .NET user secrets, never committed credentials.

| Environment variable | Used by |
| --- | --- |
| `ConnectionStrings__DefaultConnection` | User API, Alert API, checker |
| `ServiceBus__ConnectionString` | Three workers |
| `ServiceBus__PriceUpdatesQueue` | Fetcher, checker (default `flight-price-updates`) |
| `ServiceBus__NotificationsQueue` | Checker, notification worker (default `flight-alert-notifications`) |
| `DemoFlight__FlightNumber`, `DemoFlight__Airline` | Fetcher (default `DEMO123`, `Demo Airways`) |
| `Demo__InitializeDatabase` | User API (Development only; opt-in disposable schema creation) |

For a local container build, run from the repository root:

```bash
docker build -f FlightNotificationSystem.PriceFetcher/Dockerfile -t fns-price-fetcher .
```

## Deliberate design limits

- A flight number identifies one demo flight; all prices use EUR. Real itineraries, dates, currencies and external providers are out of scope.
- The demo uses one checker instance and a shared SQL database. The database and Service Bus writes are not transactionally atomic: notification IDs are stable on retry, and the emulator notification queue enables duplicate detection. A crash or retry outside the deduplication window can still cause duplicates. This is not an exactly-once system.
- The APIs are for isolated local development without authentication. Do not expose them publicly or use real traveler records.
- Schema initialization uses EF Core `EnsureCreated` on a fresh demo database. A database previously created from another version needs a new empty database, not automatic destructive migration.

No Kubernetes, distributed orchestration framework, production delivery provider or transactional outbox is necessary for this small demonstration.
