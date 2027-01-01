using System.Text.Json;
using Azure.Messaging.ServiceBus;
using FlightNotificationSystem.FlightPriceChangeChecker.Services;
using FlightNotificationSystem.Shared.Models;

namespace FlightNotificationSystem.FlightPriceChangeChecker;

public sealed class PriceChangeWorker(
    ServiceBusClient client,
    IConfiguration configuration,
    IServiceScopeFactory scopes,
    ILogger<PriceChangeWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await using var processor = client.CreateProcessor(
            configuration["ServiceBus:PriceUpdatesQueue"]!,
            new ServiceBusProcessorOptions { AutoCompleteMessages = false, MaxConcurrentCalls = 1 });

        processor.ProcessMessageAsync += HandleMessageAsync;
        processor.ProcessErrorAsync += args =>
        {
            logger.LogError(args.Exception, "Price update processing failed ({ErrorSource})", args.ErrorSource);
            return Task.CompletedTask;
        };

        try
        {
            await processor.StartProcessingAsync(stoppingToken);
            logger.LogInformation("Listening for flight price updates.");
            await Task.Delay(Timeout.InfiniteTimeSpan, stoppingToken);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Expected on host shutdown.
        }
        finally
        {
            if (processor.IsProcessing)
                await processor.StopProcessingAsync();
        }
    }

    private async Task HandleMessageAsync(ProcessMessageEventArgs args)
    {
        FlightPriceUpdated? update;
        try
        {
            update = args.Message.Body.ToObjectFromJson<FlightPriceUpdated>();
        }
        catch (JsonException)
        {
            update = null;
        }

        if (args.Message.Subject != nameof(FlightPriceUpdated) || update is null || !update.IsValid())
        {
            await args.DeadLetterMessageAsync(args.Message, "InvalidPriceUpdate",
                cancellationToken: args.CancellationToken);
            return;
        }

        await using var scope = scopes.CreateAsyncScope();
        var handler = scope.ServiceProvider.GetRequiredService<FlightPriceUpdateHandler>();
        await handler.HandleAsync(update, args.Message.MessageId, args.CancellationToken);
        await args.CompleteMessageAsync(args.Message, args.CancellationToken);
    }
}
