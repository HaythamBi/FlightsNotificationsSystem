namespace FlightNotificationSystem.PriceFetcher;

public sealed class PriceFetcherBackgroundService(FlightPriceFetcherService priceFetcherService)
    : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                await priceFetcherService.FetchAndSendPriceChangeAsync(stoppingToken);
                await Task.Delay(TimeSpan.FromSeconds(10), stoppingToken);
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Expected on host shutdown.
        }
    }
}
