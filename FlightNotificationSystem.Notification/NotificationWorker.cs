using FlightNotificationSystem.Notification.Interfaces;

public class NotificationWorker : BackgroundService
{
    private readonly INotificationService _notificationService;
    private readonly ILogger<NotificationWorker> _logger;

    public NotificationWorker(INotificationService notificationService, ILogger<NotificationWorker> logger)
    {
        _notificationService = notificationService;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Notification Worker running.");
        try
        {
            await _notificationService.StartProcessingAsync(stoppingToken);
            await Task.Delay(Timeout.InfiniteTimeSpan, stoppingToken);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Expected on host shutdown.
        }
        finally
        {
            _logger.LogInformation("Notification Worker is stopping.");
            await _notificationService.StopProcessingAsync();
        }
    }
}
