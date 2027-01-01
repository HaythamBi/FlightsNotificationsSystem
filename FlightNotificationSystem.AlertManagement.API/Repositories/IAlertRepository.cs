using FlightNotificationSystem.Data.Models;

namespace FlightNotificationSystem.AlertManagement.API.Repositories;

public interface IAlertRepository
{
    Task<List<Alert>> GetAlertsAsync(CancellationToken cancellationToken);
    Task<Alert?> GetAlertByIdAsync(int id, CancellationToken cancellationToken);
    Task<bool> UserExistsAsync(int userId, CancellationToken cancellationToken);
    Task AddAlertAsync(Alert alert, CancellationToken cancellationToken);
    Task SaveChangesAsync(CancellationToken cancellationToken);
    Task DeleteAlertAsync(int id, CancellationToken cancellationToken);
}
