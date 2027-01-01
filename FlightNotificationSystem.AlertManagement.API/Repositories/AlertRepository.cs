using FlightNotificationSystem.Data;
using FlightNotificationSystem.Data.Models;
using Microsoft.EntityFrameworkCore;

namespace FlightNotificationSystem.AlertManagement.API.Repositories;

public sealed class AlertRepository(ApplicationDbContext context) : IAlertRepository
{
    public Task<List<Alert>> GetAlertsAsync(CancellationToken cancellationToken) =>
        context.Alerts.AsNoTracking().OrderBy(alert => alert.Id).ToListAsync(cancellationToken);

    public Task<Alert?> GetAlertByIdAsync(int id, CancellationToken cancellationToken) =>
        context.Alerts.SingleOrDefaultAsync(alert => alert.Id == id, cancellationToken);

    public Task<bool> UserExistsAsync(int userId, CancellationToken cancellationToken) =>
        context.Users.AnyAsync(user => user.Id == userId, cancellationToken);

    public async Task AddAlertAsync(Alert alert, CancellationToken cancellationToken)
    {
        context.Alerts.Add(alert);
        await SaveChangesAsync(cancellationToken);
    }

    public async Task SaveChangesAsync(CancellationToken cancellationToken) =>
        await context.SaveChangesAsync(cancellationToken);

    public async Task DeleteAlertAsync(int id, CancellationToken cancellationToken)
    {
        var alert = await GetAlertByIdAsync(id, cancellationToken);
        if (alert is not null)
        {
            context.Alerts.Remove(alert);
            await SaveChangesAsync(cancellationToken);
        }
    }
}
