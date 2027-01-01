using Azure.Messaging.ServiceBus;
using FlightNotificationSystem.FlightPriceChangeChecker.Interfaces;
using FlightNotificationSystem.Shared.Models;

namespace FlightNotificationSystem.FlightPriceChangeChecker.Services;

public sealed class ServiceBusNotificationPublisher : INotificationPublisher, IAsyncDisposable
{
    private readonly ServiceBusSender _sender;

    public ServiceBusNotificationPublisher(ServiceBusClient client, IConfiguration configuration)
    {
        _sender = client.CreateSender(configuration["ServiceBus:NotificationsQueue"]!);
    }

    public Task PublishAsync(AlertTriggered notification, string messageId, CancellationToken cancellationToken)
    {
        var message = new ServiceBusMessage(BinaryData.FromObjectAsJson(notification))
        {
            MessageId = messageId,
            Subject = nameof(AlertTriggered),
            ContentType = "application/json"
        };

        return _sender.SendMessageAsync(message, cancellationToken);
    }

    public ValueTask DisposeAsync() => _sender.DisposeAsync();
}
