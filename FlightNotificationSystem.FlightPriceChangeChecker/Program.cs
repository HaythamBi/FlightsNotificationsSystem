using Azure.Messaging.ServiceBus;
using FlightNotificationSystem.Data;
using FlightNotificationSystem.FlightPriceChangeChecker;
using FlightNotificationSystem.FlightPriceChangeChecker.Interfaces;
using FlightNotificationSystem.FlightPriceChangeChecker.Services;
using Microsoft.EntityFrameworkCore;

Host.CreateDefaultBuilder(args)
    .ConfigureServices((context, services) =>
    {
        var configuration = context.Configuration;
        var connectionString = configuration["ServiceBus:ConnectionString"];
        var priceQueue = configuration["ServiceBus:PriceUpdatesQueue"];
        var notificationsQueue = configuration["ServiceBus:NotificationsQueue"];
        var database = configuration.GetConnectionString("DefaultConnection");

        if (string.IsNullOrWhiteSpace(connectionString) || string.IsNullOrWhiteSpace(priceQueue) ||
            string.IsNullOrWhiteSpace(notificationsQueue))
            throw new InvalidOperationException("Configure the ServiceBus connection and both queue names.");
        if (string.Equals(priceQueue, notificationsQueue, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Price updates and notifications must use different queues.");
        if (string.IsNullOrWhiteSpace(database))
            throw new InvalidOperationException("Configure ConnectionStrings__DefaultConnection.");

        services.AddSingleton(_ => new ServiceBusClient(connectionString));
        services.AddDbContext<ApplicationDbContext>(options => options.UseSqlServer(database));
        services.AddSingleton<INotificationPublisher, ServiceBusNotificationPublisher>();
        services.AddScoped<FlightPriceUpdateHandler>();
        services.AddHostedService<PriceChangeWorker>();
    })
    .Build()
    .Run();
