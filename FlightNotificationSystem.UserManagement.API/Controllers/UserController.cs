using FlightNotificationSystem.Data.Models;
using FlightNotificationSystem.UserManagement.API.Entities;
using FlightNotificationSystem.UserManagement.API.Repositories;
using Microsoft.AspNetCore.Mvc;

namespace FlightNotificationSystem.UserManagement.API.Controllers;

[Route("api/[controller]")]
[ApiController]
public sealed class UserController(IUserRepository repository) : ControllerBase
{
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetUser(int id, CancellationToken cancellationToken)
    {
        var user = await repository.GetUserByIdAsync(id, cancellationToken);
        return user is null ? NotFound() : Ok(ToDto(user));
    }

    [HttpPost]
    public async Task<IActionResult> CreateUser(UserRequest request, CancellationToken cancellationToken)
    {
        var user = new User { Name = request.Name.Trim(), Email = request.Email.Trim() };
        await repository.AddUserAsync(user, cancellationToken);
        return CreatedAtAction(nameof(GetUser), new { id = user.Id }, ToDto(user));
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> UpdateUser(int id, UserRequest request, CancellationToken cancellationToken)
    {
        var user = await repository.GetUserByIdAsync(id, cancellationToken);
        if (user is null)
            return NotFound();

        user.Name = request.Name.Trim();
        user.Email = request.Email.Trim();
        await repository.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> DeleteUser(int id, CancellationToken cancellationToken)
    {
        await repository.DeleteUserAsync(id, cancellationToken);
        return NoContent();
    }

    private static UserDto ToDto(User user) => new(user.Id, user.Name, user.Email);
}
