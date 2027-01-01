namespace FlightNotificationSystem.Data.Models;

public class Flight
{
    public int Id { get; set; }
    public required string FlightNumber { get; set; }
    public required string Airline { get; set; }
    public decimal Price { get; set; }
    public DateTimeOffset LastObservedAt { get; set; }
}
