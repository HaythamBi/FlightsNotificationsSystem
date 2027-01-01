#!/usr/bin/env bash
# Requires the .NET 10 SDK, Docker Compose, curl and Python 3.
# Starts only local demo infrastructure and processes, never connects to real Azure.
set -euo pipefail

cd "$(dirname "$0")/.."
: "${ACCEPT_EULA:?Review the SQL Server and emulator license terms, then set ACCEPT_EULA=Y}"
: "${MSSQL_SA_PASSWORD:?Set a strong local development password}"
if [[ "$ACCEPT_EULA" != "Y" ]]; then
  echo "License acceptance is required to start the local demo infrastructure." >&2
  exit 1
fi

export ASPNETCORE_ENVIRONMENT=Development DOTNET_ENVIRONMENT=Development
export ConnectionStrings__DefaultConnection="Server=127.0.0.1,1433;Database=FlightsNotificationsDemoV2;User ID=sa;Password=$MSSQL_SA_PASSWORD;Encrypt=True;TrustServerCertificate=True"
# This is the documented static, local-only emulator connection string.
export ServiceBus__ConnectionString="Endpoint=sb://localhost;SharedAccessKeyName=RootManageSharedAccessKey;SharedAccessKey=SAS_KEY_VALUE;UseDevelopmentEmulator=true;"
export ServiceBus__PriceUpdatesQueue=flight-price-updates
export ServiceBus__NotificationsQueue=flight-alert-notifications
export DemoFlight__FlightNumber="DEMO$(date +%s)"
export DemoFlight__Airline="Demo Airways"

docker compose up -d
wait_url() {
  local url="$1"
  for ((i = 0; i < 90; i++)); do
    if curl --max-time 2 --fail --silent "$url" >/dev/null; then return 0; fi
    sleep 2
  done
  echo "Timed out waiting for $url" >&2
  return 1
}
wait_url http://127.0.0.1:5300/health

dotnet build FlightsNotificationsSystem.sln --configuration Release
logs=$(mktemp -d)
pids=()
cleanup() {
  for pid in "${pids[@]}"; do
    kill "$pid" 2>/dev/null || true
    wait "$pid" 2>/dev/null || true
  done
  echo "Service logs: $logs. Demo infrastructure is still running; use docker compose down when finished."
}
trap cleanup EXIT
start_service() {
  local project="FlightNotificationSystem.$1"
  shift
  (
    cd "$project"
    exec dotnet "bin/Release/net10.0/$project.dll" "$@"
  ) >"$logs/$project.log" 2>&1 &
  pids+=("$!")
}

# Initialize the fresh demo schema once, before the other services use it.
export Demo__InitializeDatabase=true
start_service UserManagement.API --urls http://127.0.0.1:15042
wait_url http://127.0.0.1:15042/swagger/index.html
unset Demo__InitializeDatabase
start_service AlertManagement.API --urls http://127.0.0.1:15192
wait_url http://127.0.0.1:15192/api/alert

user_id=$(curl --fail --silent --show-error -X POST http://127.0.0.1:15042/api/user \
  -H 'Content-Type: application/json' -d '{"name":"Demo Traveler","email":"traveler@example.test"}' |
  python3 -c 'import json,sys; print(json.load(sys.stdin)["id"])')
alert_id=$(curl --fail --silent --show-error -X POST http://127.0.0.1:15192/api/alert \
  -H 'Content-Type: application/json' \
  -d "{\"userId\":$user_id,\"flightNumber\":\"$DemoFlight__FlightNumber\",\"targetPrice\":150}" |
  python3 -c 'import json,sys; print(json.load(sys.stdin)["id"])')

start_service FlightPriceChangeChecker
start_service Notification
start_service PriceFetcher

# Demo sequence: EUR 240 -> 180 -> 120, so the 150 target triggers on the third observation.
for ((i = 0; i < 60; i++)); do
  if grep -Fq "ALERT TRIGGERED: user $user_id, alert $alert_id, flight $DemoFlight__FlightNumber" \
      "$logs/FlightNotificationSystem.Notification.log" &&
    curl --fail --silent "http://127.0.0.1:15192/api/alert/$alert_id" |
      python3 -c 'import json,sys; sys.exit(0 if json.load(sys.stdin)["isTargetReached"] else 1)'; then
    echo "Success: the notification worker received the matching alert and the API reports the target reached."
    exit 0
  fi
  sleep 2
done
echo "Demo did not complete within 120 seconds. Check the service logs." >&2
exit 1
