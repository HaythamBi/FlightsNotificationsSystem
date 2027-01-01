using FlightNotificationSystem.Data.Models;
using Microsoft.EntityFrameworkCore;

namespace FlightNotificationSystem.Data;

public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<Flight> Flights => Set<Flight>();
    public DbSet<Alert> Alerts => Set<Alert>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>(entity =>
        {
            entity.Property(user => user.Name).IsRequired().HasMaxLength(100);
            entity.Property(user => user.Email).IsRequired().HasMaxLength(100);
        });

        modelBuilder.Entity<Flight>(entity =>
        {
            entity.HasIndex(flight => flight.FlightNumber).IsUnique();
            entity.Property(flight => flight.FlightNumber).IsRequired().HasMaxLength(50);
            entity.Property(flight => flight.Airline).IsRequired().HasMaxLength(100);
            entity.Property(flight => flight.Price).HasPrecision(18, 2);
        });

        modelBuilder.Entity<Alert>(entity =>
        {
            entity.HasIndex(alert => alert.FlightNumber);
            entity.Property(alert => alert.FlightNumber).IsRequired().HasMaxLength(50);
            entity.Property(alert => alert.TargetPrice).HasPrecision(18, 2);
            entity.HasOne<User>()
                .WithMany()
                .HasForeignKey(alert => alert.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
