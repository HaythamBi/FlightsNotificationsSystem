using System.Collections.Concurrent;
using FlightNotificationSystem.FlightPriceChangeChecker.Interfaces;
using FlightNotificationSystem.Shared.Models;

namespace FlightNotificationSystem.FlightPriceChangeChecker.Services;

// Proof-of-concept only. Broker-backed message intake and publishing are a later milestone.
public class QueueService : IQueueService
{
    private readonly ConcurrentQueue<AlertMessage> _alertMessages = new();
    private readonly ConcurrentQueue<AlertMessage> _flightPriceChangeMessages = new();

    public Task<AlertMessage?> DequeueAlertMessageAsync()
    {
        return Task.FromResult(_alertMessages.TryDequeue(out var message) ? message : null);
    }

    public Task EnqueueFlightPriceChangeMessageAsync(AlertMessage alertMessage)
    {
        _flightPriceChangeMessages.Enqueue(alertMessage);
        return Task.CompletedTask;
    }
}
