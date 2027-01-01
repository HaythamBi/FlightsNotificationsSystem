using FlightNotificationSystem.AlertManagement.API.Controllers;
using FlightNotificationSystem.AlertManagement.API.Entities;
using FlightNotificationSystem.AlertManagement.API.Repositories;
using FlightNotificationSystem.Data;
using FlightNotificationSystem.UserManagement.API.Controllers;
using FlightNotificationSystem.UserManagement.API.Entities;
using FlightNotificationSystem.UserManagement.API.Repositories;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace FlightNotificationSystem.Tests;

public sealed class ApiContractTests
{
    [Fact]
    public async Task CreatedUserGetsRealIdAndAlertReferencesThatUser()
    {
        var ct = TestContext.Current.CancellationToken;
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync(ct);
        await using var db = new ApplicationDbContext(
            new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlite(connection).Options);
        await db.Database.EnsureCreatedAsync(ct);

        var users = new UserController(new UserRepository(db));
        var result = Assert.IsType<CreatedAtActionResult>(await users.CreateUser(
            new UserRequest { Name = "Demo", Email = "demo@example.test" }, ct));
        var user = Assert.IsType<UserDto>(result.Value);
        Assert.True(user.Id > 0);
        Assert.IsType<NotFoundResult>(await users.GetUser(user.Id + 100, ct));

        var alerts = new AlertController(new AlertRepository(db));
        Assert.IsType<BadRequestObjectResult>(await alerts.CreateAlert(
            new AlertRequest { UserId = user.Id + 100, FlightNumber = "DEMO123", TargetPrice = 150m }, ct));
        var created = Assert.IsType<CreatedAtActionResult>(await alerts.CreateAlert(
            new AlertRequest { UserId = user.Id, FlightNumber = " demo123 ", TargetPrice = 150m }, ct));
        var alert = Assert.IsType<AlertDto>(created.Value);
        Assert.Equal(user.Id, alert.UserId);
        Assert.Equal("DEMO123", alert.FlightNumber);
        Assert.False(alert.IsTargetReached);

        // Updating an identical alert does not re-arm it; changing its target does.
        var saved = await db.Alerts.SingleAsync(a => a.Id == alert.Id, ct);
        saved.IsTargetReached = true;
        await db.SaveChangesAsync(ct);
        Assert.IsType<NoContentResult>(await alerts.UpdateAlert(alert.Id,
            new AlertRequest { UserId = user.Id, FlightNumber = "DEMO123", TargetPrice = 150m }, ct));
        Assert.True(saved.IsTargetReached);

        Assert.IsType<NoContentResult>(await alerts.UpdateAlert(alert.Id,
            new AlertRequest { UserId = user.Id, FlightNumber = "DEMO123", TargetPrice = 140m }, ct));
        Assert.False(saved.IsTargetReached);
    }
}
