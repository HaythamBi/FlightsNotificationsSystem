using Azure.Messaging.ServiceBus;
using FlightNotificationSystem.Notification.Interfaces;
using FlightNotificationSystem.Notification.Services;

Host.CreateDefaultBuilder(args)
    .ConfigureServices((context, services) =>
    {
        var configuration = context.Configuration;
        var connection = configuration["ServiceBus:ConnectionString"];
        var queue = configuration["ServiceBus:NotificationsQueue"];
        if (string.IsNullOrWhiteSpace(connection) || string.IsNullOrWhiteSpace(queue))
            throw new InvalidOperationException("Configure ServiceBus__ConnectionString and ServiceBus__NotificationsQueue.");

        services.AddSingleton(_ => new ServiceBusClient(connection));
        services.AddSingleton<INotificationService, NotificationService>();
        services.AddHostedService<NotificationWorker>();
    })
    .Build()
    .Run();
