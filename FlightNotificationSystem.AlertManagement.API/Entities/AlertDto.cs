namespace FlightNotificationSystem.AlertManagement.API.Entities;

public sealed record AlertDto(
    int Id, int UserId, string FlightNumber, decimal TargetPrice, DateTimeOffset AlertDate, bool IsTargetReached);
