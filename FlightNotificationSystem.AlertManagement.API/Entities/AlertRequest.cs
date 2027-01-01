using System.ComponentModel.DataAnnotations;

namespace FlightNotificationSystem.AlertManagement.API.Entities;

public sealed class AlertRequest
{
    [Range(1, int.MaxValue)]
    public int UserId { get; init; }

    [Required, StringLength(50)]
    public required string FlightNumber { get; init; }

    [Range(typeof(decimal), "0.01", "1000000.00")]
    public decimal TargetPrice { get; init; }
}
