using FlightNotificationSystem.Data;
using FlightNotificationSystem.Data.Models;
using FlightNotificationSystem.FlightPriceChangeChecker.Interfaces;
using FlightNotificationSystem.FlightPriceChangeChecker.Services;
using FlightNotificationSystem.Shared.Models;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace FlightNotificationSystem.Tests;

public sealed class FlightPriceUpdateHandlerTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;
    private static readonly DateTimeOffset Start = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task MatchesOnlyTheRightFlightAndTargetIncludingEquality()
    {
        await using var scenario = await Scenario.CreateAsync();
        var match = await scenario.AddAlertAsync("DEMO123", 150m);
        await scenario.AddAlertAsync("DEMO123", 120m);
        await scenario.AddAlertAsync("OTHER123", 500m);

        await scenario.HandleAsync(240m, 1);
        Assert.Empty(scenario.Publisher.Delivered);
        await scenario.HandleAsync(150m, 2);

        var notification = Assert.Single(scenario.Publisher.Delivered).Notification;
        Assert.Equal(match.Id, notification.AlertId);
        Assert.Equal(match.UserId, notification.UserId);
        Assert.Equal(150m, notification.Price);
        Assert.Equal(240m, notification.PreviousPrice);
        Assert.True(notification.IsValid());

        scenario.Db.ChangeTracker.Clear();
        var flight = await scenario.Db.Flights.SingleAsync(Ct);
        Assert.Equal(150m, flight.Price);
        Assert.True((await scenario.Db.Alerts.SingleAsync(a => a.Id == match.Id, Ct)).IsTargetReached);
    }

    [Fact]
    public async Task MultipleTravelersWithMatchingTargetsEachReceiveOneNotification()
    {
        await using var scenario = await Scenario.CreateAsync();
        var first = await scenario.AddAlertAsync("DEMO123", 150m);
        var second = await scenario.AddAlertAsync("DEMO123", 130m);
        await scenario.HandleAsync(120m, 1);

        Assert.Collection(scenario.Publisher.Delivered.OrderBy(item => item.Notification.AlertId),
            item => Assert.Equal(first.UserId, item.Notification.UserId),
            item => Assert.Equal(second.UserId, item.Notification.UserId));
    }

    [Fact]
    public async Task RepeatedBelowTargetObservationsDoNotSpamAndHigherPriceRearms()
    {
        await using var scenario = await Scenario.CreateAsync();
        await scenario.AddAlertAsync("DEMO123", 150m);

        await scenario.HandleAsync(120m, 1);
        await scenario.HandleAsync(110m, 2);
        await scenario.HandleAsync(110m, 3);
        Assert.Single(scenario.Publisher.Delivered);

        await scenario.HandleAsync(240m, 4);
        await scenario.HandleAsync(150m, 5);
        Assert.Equal(2, scenario.Publisher.Delivered.Count);
        Assert.NotEqual(scenario.Publisher.Delivered[0].Id, scenario.Publisher.Delivered[1].Id);
    }

    [Fact]
    public async Task ReplayAndOlderObservationCannotRewindRecordedPrice()
    {
        await using var scenario = await Scenario.CreateAsync();
        await scenario.AddAlertAsync("DEMO123", 150m);
        await scenario.HandleAsync(240m, 1);
        await scenario.HandleAsync(120m, 3);
        await scenario.HandleAsync(120m, 3); // Replay.
        await scenario.HandleAsync(300m, 2); // Out of order.

        Assert.Single(scenario.Publisher.Delivered);
        scenario.Db.ChangeTracker.Clear();
        var flight = await scenario.Db.Flights.SingleAsync(Ct);
        Assert.Equal(120m, flight.Price);
        Assert.Equal(Start.AddSeconds(3), flight.LastObservedAt);
    }

    [Fact]
    public async Task NewAlertCanMatchAnUnchangedPrice()
    {
        await using var scenario = await Scenario.CreateAsync();
        await scenario.HandleAsync(120m, 1);
        var alert = await scenario.AddAlertAsync("DEMO123", 150m);
        await scenario.HandleAsync(120m, 2);

        Assert.Equal(alert.Id, Assert.Single(scenario.Publisher.Delivered).Notification.AlertId);
    }

    [Fact]
    public async Task FailedPublishDoesNotPersistTargetReachedAndRetryUsesSameMessageId()
    {
        await using var scenario = await Scenario.CreateAsync();
        var alert = await scenario.AddAlertAsync("DEMO123", 150m);
        await scenario.HandleAsync(240m, 1);
        scenario.Publisher.FailNext = true;

        await Assert.ThrowsAsync<InvalidOperationException>(() => scenario.HandleAsync(120m, 2));

        // A failed broker callback disposes its scoped DbContext in the actual worker.
        scenario.Db.ChangeTracker.Clear();
        Assert.Equal(240m, (await scenario.Db.Flights.SingleAsync(Ct)).Price);
        Assert.False((await scenario.Db.Alerts.SingleAsync(a => a.Id == alert.Id, Ct)).IsTargetReached);

        await scenario.HandleAsync(120m, 2);
        Assert.Equal(2, scenario.Publisher.Attempts.Count);
        Assert.Equal(scenario.Publisher.Attempts[0], scenario.Publisher.Attempts[1]);
        Assert.Single(scenario.Publisher.Delivered);
    }

    [Fact]
    public async Task InvalidObservationIsRejectedBeforeDatabaseOrPublisherChanges()
    {
        await using var scenario = await Scenario.CreateAsync();
        await Assert.ThrowsAsync<ArgumentException>(() => scenario.HandleAsync(-1m, 1));
        Assert.False(await scenario.Db.Flights.AnyAsync(Ct));
        Assert.Empty(scenario.Publisher.Delivered);
    }

    private sealed class Scenario(SqliteConnection connection, ApplicationDbContext db) : IAsyncDisposable
    {
        public ApplicationDbContext Db => db;
        public RecordingPublisher Publisher { get; } = new();

        public static async Task<Scenario> CreateAsync()
        {
            var connection = new SqliteConnection("Data Source=:memory:");
            await connection.OpenAsync(Ct);
            var options = new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlite(connection).Options;
            var db = new ApplicationDbContext(options);
            await db.Database.EnsureCreatedAsync(Ct);
            return new Scenario(connection, db);
        }

        public async Task<Alert> AddAlertAsync(string flightNumber, decimal targetPrice)
        {
            var user = new User { Name = "Demo", Email = "demo@example.test" };
            db.Users.Add(user);
            await db.SaveChangesAsync(Ct);
            var alert = new Alert
            {
                UserId = user.Id, FlightNumber = flightNumber, TargetPrice = targetPrice,
                AlertDate = Start
            };
            db.Alerts.Add(alert);
            await db.SaveChangesAsync(Ct);
            return alert;
        }

        public Task HandleAsync(decimal price, int seconds) =>
            new FlightPriceUpdateHandler(db, Publisher).HandleAsync(new FlightPriceUpdated
            {
                FlightNumber = "DEMO123", Airline = "Demo Airways",
                Price = price, ObservedAt = Start.AddSeconds(seconds)
            }, $"quote-{seconds}", Ct);

        public async ValueTask DisposeAsync()
        {
            await db.DisposeAsync();
            await connection.DisposeAsync();
        }
    }

    private sealed class RecordingPublisher : INotificationPublisher
    {
        public List<(AlertTriggered Notification, string Id)> Delivered { get; } = [];
        public List<string> Attempts { get; } = [];
        public bool FailNext { get; set; }

        public Task PublishAsync(AlertTriggered notification, string messageId, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            Attempts.Add(messageId);
            if (FailNext)
            {
                FailNext = false;
                throw new InvalidOperationException("Simulated broker failure");
            }
            Delivered.Add((notification, messageId));
            return Task.CompletedTask;
        }
    }
}
