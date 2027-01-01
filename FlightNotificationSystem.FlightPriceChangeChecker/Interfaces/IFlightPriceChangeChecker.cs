using FlightNotificationSystem.Data;

namespace FlightNotificationSystem.FlightPriceChangeChecker.Interfaces;

public interface IFlightPriceChangeChecker
{
    Task CheckPriceChangesAsync(ApplicationDbContext dbContext, IQueueService queueService, CancellationToken cancellationToken);
}
