using Azure.Messaging.ServiceBus;
using FlightNotificationSystem.Notification.Interfaces;

public class Program
{
    public static void Main(string[] args)
    {
        CreateHostBuilder(args).Build().Run();
    }

    public static IHostBuilder CreateHostBuilder(string[] args) =>
        Host.CreateDefaultBuilder(args)
            .ConfigureServices((hostContext, services) =>
            {
                var configuration = hostContext.Configuration;
                var connectionString = configuration["ServiceBus:ConnectionString"];
                if (string.IsNullOrWhiteSpace(connectionString))
                    throw new InvalidOperationException("Configure ServiceBus__ConnectionString.");

                if (string.IsNullOrWhiteSpace(configuration["ServiceBus:FlightPriceChangeQueue"]))
                    throw new InvalidOperationException("Configure ServiceBus__FlightPriceChangeQueue.");

                services.AddSingleton(_ => new ServiceBusClient(connectionString));
                services.AddSingleton<INotificationService, NotificationService>();
                services.AddHostedService<NotificationWorker>();
            });
}
