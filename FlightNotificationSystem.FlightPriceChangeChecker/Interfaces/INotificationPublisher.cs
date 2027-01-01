using FlightNotificationSystem.Shared.Models;

namespace FlightNotificationSystem.FlightPriceChangeChecker.Interfaces;

public interface INotificationPublisher
{
    Task PublishAsync(AlertTriggered notification, string messageId, CancellationToken cancellationToken);
}
