namespace FlightNotificationSystem.Data.Models;

public class Alert
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public required string FlightNumber { get; set; }
    public decimal TargetPrice { get; set; }
    public DateTimeOffset AlertDate { get; set; }
    public bool IsTargetReached { get; set; }
}
