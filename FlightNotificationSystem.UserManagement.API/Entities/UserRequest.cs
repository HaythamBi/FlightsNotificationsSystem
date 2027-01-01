using System.ComponentModel.DataAnnotations;

namespace FlightNotificationSystem.UserManagement.API.Entities;

public sealed class UserRequest
{
    [Required, StringLength(100)]
    public required string Name { get; init; }

    [Required, EmailAddress, StringLength(100)]
    public required string Email { get; init; }
}
