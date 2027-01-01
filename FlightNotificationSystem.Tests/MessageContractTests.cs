using System.Text.Json;
using FlightNotificationSystem.Shared.Models;
using Xunit;

namespace FlightNotificationSystem.Tests;

public sealed class MessageContractTests
{
    [Fact]
    public void PriceObservationRoundTripsWithoutLosingDecimalPrecision()
    {
        var observation = new FlightPriceUpdated
        {
            FlightNumber = "DEMO123", Airline = "Demo Airways",
            Price = 123.45m, ObservedAt = DateTimeOffset.UtcNow
        };

        var decoded = JsonSerializer.Deserialize<FlightPriceUpdated>(JsonSerializer.Serialize(observation));
        Assert.NotNull(decoded);
        Assert.Equal(observation, decoded);
        Assert.True(decoded.IsValid());
    }

    [Fact]
    public void MissingRequiredPriceIsRejected()
    {
        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<FlightPriceUpdated>(
            """{"FlightNumber":"DEMO123","Airline":"Demo Airways","ObservedAt":"2026-01-01T12:00:00Z"}"""));
    }

    [Fact]
    public void InvalidNotificationCannotRepresentATargetMiss()
    {
        var notification = new AlertTriggered
        {
            AlertId = 1, UserId = 2, FlightNumber = "DEMO123",
            Price = 200m, TargetPrice = 150m, ObservedAt = DateTimeOffset.UtcNow
        };

        Assert.False(notification.IsValid());
    }
}
