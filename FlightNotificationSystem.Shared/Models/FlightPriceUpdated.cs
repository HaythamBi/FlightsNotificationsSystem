namespace FlightNotificationSystem.Shared.Models;

// FlightNumber identifies one demo flight. Prices are in EUR.
public sealed record FlightPriceUpdated
{
    public required string FlightNumber { get; init; }
    public required string Airline { get; init; }
    public required decimal Price { get; init; }
    public required DateTimeOffset ObservedAt { get; init; }

    public bool IsValid() =>
        !string.IsNullOrWhiteSpace(FlightNumber) && FlightNumber.Length <= 50 &&
        !string.IsNullOrWhiteSpace(Airline) && Airline.Length <= 100 &&
        Price > 0 && Price <= 1_000_000m && decimal.Round(Price, 2) == Price &&
        ObservedAt != default;
}
