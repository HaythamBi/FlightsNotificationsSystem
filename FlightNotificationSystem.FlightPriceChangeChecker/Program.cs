using Azure.Messaging.ServiceBus;
using FlightNotificationSystem.Data;
using FlightNotificationSystem.FlightPriceChangeChecker.Interfaces;
using FlightNotificationSystem.FlightPriceChangeChecker.Services;
using Microsoft.EntityFrameworkCore;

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
                var databaseConnectionString = configuration.GetConnectionString("DefaultConnection");
                if (string.IsNullOrWhiteSpace(databaseConnectionString))
                    throw new InvalidOperationException("Configure ConnectionStrings__DefaultConnection.");

                services.AddDbContext<ApplicationDbContext>(options =>
                    options.UseSqlServer(databaseConnectionString));
                services.AddSingleton<IQueueService, QueueService>();
                services.AddScoped<IFlightPriceChangeChecker, FlightPriceChangeChecker>();
                services.AddHostedService<PriceChangeWorker>();
            });
}
