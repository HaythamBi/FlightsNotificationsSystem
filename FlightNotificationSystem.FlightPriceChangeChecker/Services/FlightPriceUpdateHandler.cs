using System.Security.Cryptography;
using System.Text;
using FlightNotificationSystem.Data;
using FlightNotificationSystem.Data.Models;
using FlightNotificationSystem.FlightPriceChangeChecker.Interfaces;
using FlightNotificationSystem.Shared.Models;
using Microsoft.EntityFrameworkCore;

namespace FlightNotificationSystem.FlightPriceChangeChecker.Services;

public sealed class FlightPriceUpdateHandler(ApplicationDbContext db, INotificationPublisher publisher)
{
    // One consumer processes observations in sequence. Retries reuse stable notification IDs.
    public async Task HandleAsync(FlightPriceUpdated update, string sourceMessageId, CancellationToken cancellationToken)
    {
        if (!update.IsValid())
            throw new ArgumentException("Invalid price observation.", nameof(update));

        var flightNumber = update.FlightNumber.Trim().ToUpperInvariant();
        var flight = await db.Flights.SingleOrDefaultAsync(f => f.FlightNumber == flightNumber, cancellationToken);

        // A replay or a delayed older observation cannot roll back the current price.
        if (flight is not null && update.ObservedAt <= flight.LastObservedAt)
            return;

        var previousPrice = flight?.Price;

        // Track the threshold per alert, not per flight. Newly created alerts can match even
        // when the next observation has the same price; a price above target re-arms the alert.
        var alerts = await db.Alerts
            .Where(alert => alert.FlightNumber == flightNumber)
            .ToListAsync(cancellationToken);

        foreach (var alert in alerts)
        {
            var targetReached = update.Price <= alert.TargetPrice;
            if (targetReached && !alert.IsTargetReached)
            {
                var notification = new AlertTriggered
                {
                    AlertId = alert.Id,
                    UserId = alert.UserId,
                    FlightNumber = flightNumber,
                    PreviousPrice = previousPrice,
                    Price = update.Price,
                    TargetPrice = alert.TargetPrice,
                    ObservedAt = update.ObservedAt
                };
                var notificationId = Convert.ToHexString(SHA256.HashData(
                    Encoding.UTF8.GetBytes($"{sourceMessageId}:{alert.Id}")));

                // Publish before recording the observation, so a failed publish can be retried.
                // A crash between publishing and saving can duplicate notifications; this demo
                // relies on stable IDs and broker duplicate detection, not a transactional outbox.
                await publisher.PublishAsync(notification, notificationId, cancellationToken);
            }

            alert.IsTargetReached = targetReached;
        }

        if (flight is null)
        {
            db.Flights.Add(new Flight
            {
                FlightNumber = flightNumber,
                Airline = update.Airline.Trim(),
                Price = update.Price,
                LastObservedAt = update.ObservedAt
            });
        }
        else
        {
            flight.Airline = update.Airline.Trim();
            flight.Price = update.Price;
            flight.LastObservedAt = update.ObservedAt;
        }

        await db.SaveChangesAsync(cancellationToken);
    }
}
