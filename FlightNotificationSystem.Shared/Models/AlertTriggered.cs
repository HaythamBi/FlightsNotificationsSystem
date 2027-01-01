namespace FlightNotificationSystem.Shared.Models;

public sealed record AlertTriggered
{
    public required int AlertId { get; init; }
    public required int UserId { get; init; }
    public required string FlightNumber { get; init; }
    public decimal? PreviousPrice { get; init; }
    public required decimal Price { get; init; }
    public required decimal TargetPrice { get; init; }
    public required DateTimeOffset ObservedAt { get; init; }

    public bool IsValid() =>
        AlertId > 0 && UserId > 0 &&
        !string.IsNullOrWhiteSpace(FlightNumber) && FlightNumber.Length <= 50 &&
        Price > 0 && TargetPrice > 0 && Price <= TargetPrice &&
        (PreviousPrice is null || PreviousPrice > 0) &&
        ObservedAt != default;
}
