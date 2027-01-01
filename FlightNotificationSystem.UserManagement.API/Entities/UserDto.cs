namespace FlightNotificationSystem.UserManagement.API.Entities
{
    public class UserDto
    {
        public int Id { get; set; }
        public required string Name { get; set; }
        public required string Email { get; set; }
    }
}
