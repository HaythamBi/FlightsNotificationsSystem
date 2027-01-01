using FlightNotificationSystem.Data;
using FlightNotificationSystem.Data.Models;
using Microsoft.EntityFrameworkCore;

namespace FlightNotificationSystem.UserManagement.API.Repositories;

public sealed class UserRepository(ApplicationDbContext context) : IUserRepository
{
    public Task<User?> GetUserByIdAsync(int id, CancellationToken cancellationToken) =>
        context.Users.SingleOrDefaultAsync(user => user.Id == id, cancellationToken);

    public async Task AddUserAsync(User user, CancellationToken cancellationToken)
    {
        context.Users.Add(user);
        await SaveChangesAsync(cancellationToken);
    }

    public async Task SaveChangesAsync(CancellationToken cancellationToken) =>
        await context.SaveChangesAsync(cancellationToken);

    public async Task DeleteUserAsync(int id, CancellationToken cancellationToken)
    {
        var user = await GetUserByIdAsync(id, cancellationToken);
        if (user is not null)
        {
            context.Users.Remove(user);
            await SaveChangesAsync(cancellationToken);
        }
    }
}
