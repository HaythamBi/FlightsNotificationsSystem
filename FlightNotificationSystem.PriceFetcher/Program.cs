using Azure.Messaging.ServiceBus;
using FlightNotificationSystem.PriceFetcher;

Host.CreateDefaultBuilder(args)
    .ConfigureServices((context, services) =>
    {
        var configuration = context.Configuration;
        var connection = configuration["ServiceBus:ConnectionString"];
        var queue = configuration["ServiceBus:PriceUpdatesQueue"];
        var flightNumber = configuration["DemoFlight:FlightNumber"];
        var airline = configuration["DemoFlight:Airline"];

        if (string.IsNullOrWhiteSpace(connection) || string.IsNullOrWhiteSpace(queue))
            throw new InvalidOperationException("Configure ServiceBus__ConnectionString and ServiceBus__PriceUpdatesQueue.");
        if (string.IsNullOrWhiteSpace(flightNumber) || flightNumber.Trim().Length > 50 ||
            string.IsNullOrWhiteSpace(airline) || airline.Trim().Length > 100)
            throw new InvalidOperationException("Configure valid DemoFlight__FlightNumber and DemoFlight__Airline.");

        services.AddSingleton(_ => new ServiceBusClient(connection));
        services.AddSingleton<FlightPriceFetcherService>();
        services.AddHostedService<PriceFetcherBackgroundService>();
    })
    .Build()
    .Run();
