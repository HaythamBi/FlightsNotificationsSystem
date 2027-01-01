using FlightNotificationSystem.Shared.Models;

namespace FlightNotificationSystem.FlightPriceChangeChecker.Interfaces;

public interface IQueueService
{
    Task<AlertMessage?> DequeueAlertMessageAsync();
    Task EnqueueFlightPriceChangeMessageAsync(AlertMessage alertMessage);
}
