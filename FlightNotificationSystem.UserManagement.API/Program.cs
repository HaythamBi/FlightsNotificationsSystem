using FlightNotificationSystem.Data;
using Microsoft.EntityFrameworkCore;

namespace FlightNotificationSystem.UserManagement.API;

public static class Program
{
    public static async Task Main(string[] args)
    {
        using var host = CreateHostBuilder(args).Build();
        var configuration = host.Services.GetRequiredService<IConfiguration>();
        var environment = host.Services.GetRequiredService<IHostEnvironment>();

        // An opt-in schema bootstrap for an empty, disposable demo database only.
        if (configuration.GetValue<bool>("Demo:InitializeDatabase"))
        {
            if (!environment.IsDevelopment())
                throw new InvalidOperationException("Demo database initialization is available only in Development.");

            await using var scope = host.Services.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            await db.Database.EnsureCreatedAsync();
        }

        await host.RunAsync();
    }

    public static IHostBuilder CreateHostBuilder(string[] args) =>
        Host.CreateDefaultBuilder(args)
            .ConfigureWebHostDefaults(webBuilder => webBuilder.UseStartup<Startup>());
}
