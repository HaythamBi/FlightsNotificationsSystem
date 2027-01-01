namespace FlightNotificationSystem.Notification.Interfaces
{
    public interface INotificationService
    {
        Task StartProcessingAsync(CancellationToken cancellationToken);

        Task StopProcessingAsync();
    }
}
