public class PriceFetcherBackgroundService : BackgroundService
{
    private readonly FlightPriceFetcherService _priceFetcherService;

    public PriceFetcherBackgroundService(FlightPriceFetcherService priceFetcherService)
    {
        _priceFetcherService = priceFetcherService;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                await _priceFetcherService.FetchAndSendPriceChangeAsync(stoppingToken);
                await Task.Delay(TimeSpan.FromSeconds(10), stoppingToken);
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Expected on host shutdown.
        }
    }
}
