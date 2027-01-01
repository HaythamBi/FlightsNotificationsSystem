using System.Text.Json;

namespace FlightNotificationSystem.Shared.Models
{
    public class AlertMessage
    {
        public int FlightId { get; set; }
        public decimal Price { get; set; }
        public required string UserId { get; set; }

        public string ToJson()
        {
            return JsonSerializer.Serialize(this);
        }

        public static AlertMessage FromJson(string json)
        {
            return JsonSerializer.Deserialize<AlertMessage>(json)
                ?? throw new JsonException("Expected a non-null alert message.");
        }
    }
}
