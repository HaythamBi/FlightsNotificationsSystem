using Azure.Messaging.ServiceBus;
using FlightNotificationSystem.Shared.Models;

namespace FlightNotificationSystem.PriceFetcher;

// A deterministic demo feed, not a live airline API. Each cycle crosses typical target prices.
public sealed class FlightPriceFetcherService : IAsyncDisposable
{
    private static readonly decimal[] Prices = [240m, 180m, 120m, 240m];
    private readonly ServiceBusSender _sender;
    private readonly string _flightNumber;
    private readonly string _airline;
    private readonly ILogger<FlightPriceFetcherService> _logger;
    private int _nextPrice;

    public FlightPriceFetcherService(ServiceBusClient client, IConfiguration configuration,
        ILogger<FlightPriceFetcherService> logger)
    {
        _sender = client.CreateSender(configuration["ServiceBus:PriceUpdatesQueue"]!);
        _flightNumber = configuration["DemoFlight:FlightNumber"]!.Trim().ToUpperInvariant();
        _airline = configuration["DemoFlight:Airline"]!.Trim();
        _logger = logger;
    }

    public async Task FetchAndSendPriceChangeAsync(CancellationToken cancellationToken)
    {
        var update = new FlightPriceUpdated
        {
            FlightNumber = _flightNumber,
            Airline = _airline,
            Price = Prices[_nextPrice],
            ObservedAt = DateTimeOffset.UtcNow
        };

        var message = new ServiceBusMessage(BinaryData.FromObjectAsJson(update))
        {
            MessageId = Guid.NewGuid().ToString("N"),
            Subject = nameof(FlightPriceUpdated),
            ContentType = "application/json"
        };

        await _sender.SendMessageAsync(message, cancellationToken);
        _logger.LogInformation("Published {FlightNumber} at EUR {Price}", update.FlightNumber, update.Price);
        _nextPrice = (_nextPrice + 1) % Prices.Length;
    }

    public ValueTask DisposeAsync() => _sender.DisposeAsync();
}
