using FlightNotificationSystem.Data;
using FlightNotificationSystem.FlightPriceChangeChecker.Interfaces;

public class PriceChangeWorker : BackgroundService
{
    private readonly ILogger<PriceChangeWorker> _logger;
    private readonly IServiceScopeFactory _serviceScopeFactory;

    public PriceChangeWorker(IServiceScopeFactory serviceScopeFactory, ILogger<PriceChangeWorker> logger)
    {
        _logger = logger;
        _serviceScopeFactory = serviceScopeFactory;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Price Change Worker running.");
        try
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                // A fresh unit of work per iteration; never retain a scoped DbContext in the hosted singleton.
                await using (var scope = _serviceScopeFactory.CreateAsyncScope())
                {
                    var checker = scope.ServiceProvider.GetRequiredService<IFlightPriceChangeChecker>();
                    var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                    var queueService = scope.ServiceProvider.GetRequiredService<IQueueService>();
                    await checker.CheckPriceChangesAsync(dbContext, queueService, stoppingToken);
                }

                await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken);
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Expected on host shutdown.
        }
        finally
        {
            _logger.LogInformation("Price Change Worker is stopping.");
        }
    }
}
