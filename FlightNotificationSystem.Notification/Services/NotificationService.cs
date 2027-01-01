using System.Text.Json;
using Azure.Messaging.ServiceBus;
using FlightNotificationSystem.Notification.Interfaces;
using FlightNotificationSystem.Shared.Models;

namespace FlightNotificationSystem.Notification.Services;

public sealed class NotificationService : INotificationService
{
    private readonly ServiceBusProcessor _processor;
    private readonly ILogger<NotificationService> _logger;

    public NotificationService(ServiceBusClient client, IConfiguration configuration, ILogger<NotificationService> logger)
    {
        _logger = logger;
        _processor = client.CreateProcessor(configuration["ServiceBus:NotificationsQueue"]!,
            new ServiceBusProcessorOptions { AutoCompleteMessages = false });
    }

    public async Task StartProcessingAsync(CancellationToken cancellationToken)
    {
        _processor.ProcessMessageAsync += HandleMessageAsync;
        _processor.ProcessErrorAsync += args =>
        {
            _logger.LogError(args.Exception, "Notification processing failed ({ErrorSource})", args.ErrorSource);
            return Task.CompletedTask;
        };
        await _processor.StartProcessingAsync(cancellationToken);
        _logger.LogInformation("Listening for triggered alerts.");
    }

    public async Task StopProcessingAsync()
    {
        try
        {
            if (_processor.IsProcessing)
                await _processor.StopProcessingAsync();
        }
        finally
        {
            await _processor.DisposeAsync();
        }
    }

    private async Task HandleMessageAsync(ProcessMessageEventArgs args)
    {
        AlertTriggered? notification;
        try
        {
            notification = args.Message.Body.ToObjectFromJson<AlertTriggered>();
        }
        catch (JsonException)
        {
            notification = null;
        }

        if (args.Message.Subject != nameof(AlertTriggered) || notification is null || !notification.IsValid())
        {
            await args.DeadLetterMessageAsync(args.Message, "InvalidNotification",
                cancellationToken: args.CancellationToken);
            return;
        }

        // Console output is the explicit demo delivery channel. No email/push provider or PII is needed.
        _logger.LogInformation(
            "ALERT TRIGGERED: user {UserId}, alert {AlertId}, flight {FlightNumber}, EUR {Price} <= target EUR {TargetPrice}",
            notification.UserId, notification.AlertId, notification.FlightNumber, notification.Price, notification.TargetPrice);

        await args.CompleteMessageAsync(args.Message, args.CancellationToken);
    }
}
