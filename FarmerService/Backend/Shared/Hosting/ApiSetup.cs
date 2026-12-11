using System.Diagnostics;
using AgriConnect.Contracts.DTOs;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AgriConnect.Hosting;

// Shared database initialization, HTTP peer client setup, and CORS configuration for each microservice.
public static class ApiSetup
{
    public static void UseOwnedDatabase(
        DbContextOptionsBuilder options,
        IConfiguration config,
        string owner
    )
    {
        if (config["DatabaseProvider"] == "Sqlite")
        {
            string dir =
                config["DataDir"]
                ?? Path.Combine(AppContext.BaseDirectory, ".runtime");
            Directory.CreateDirectory(dir);
            options.UseSqlite(
                new Microsoft.Data.Sqlite.SqliteConnectionStringBuilder
                {
                    DataSource = Path.Combine(dir, owner + ".db"),
                    DefaultTimeout = 10,
                }.ToString()
            );
        }
        else
        {
            var cs =
                config.GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException("Missing database connection.");
            var db = new Microsoft.Data.SqlClient.SqlConnectionStringBuilder(cs).InitialCatalog;
            if (!db.EndsWith("_" + owner + "Db", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException(
                    $"Use a separate database ending in _{owner}Db. The old shared database must not be used."
                );
            options.UseSqlServer(cs);
        }
    }

    public static async Task PrepareDatabaseAsync<T>(this WebApplication app)
        where T : DbContext
    {
        using var scope = app.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<T>();
        if (db.Database.IsSqlite())
            await db.Database.EnsureCreatedAsync();
        else
            await db.Database.MigrateAsync();
    }

    public static void AddAgriHttp(this WebApplicationBuilder builder)
    {
        builder.WebHost.ConfigureKestrel(k => k.Limits.MaxRequestBodySize = 5242880);
        builder
            .Services.AddHttpClient("services", c => c.Timeout = TimeSpan.FromSeconds(12))
            .ConfigurePrimaryHttpMessageHandler(
                () =>
                    new SocketsHttpHandler
                    {
                        AllowAutoRedirect = false,
                        UseCookies = false,
                        ConnectTimeout = TimeSpan.FromMilliseconds(500),
                    }
            );
        builder.Services.AddScoped<PeerClient>();
        builder.Services.AddCors(options =>
        {
            options.AddPolicy(
                "StandalonePeers",
                policy =>
                    policy.AllowAnyOrigin().AllowAnyMethod().AllowAnyHeader()
            );
        });
        builder.Services.Configure<ApiBehaviorOptions>(options =>
            options.InvalidModelStateResponseFactory = context => new BadRequestObjectResult(
                new ErrorResponseDto
                {
                    Message = "Check the required fields, numbers and dates in this form.",
                }
            )
        );
    }

    // Open the service URL in the user's default browser once Kestrel starts listening.
    public static void OpenBrowserOnStart(this WebApplication app)
    {
        if (
            Environment.GetEnvironmentVariable("AGRI_NO_BROWSER") == "1"
            || Environment.GetEnvironmentVariable("DOTNET_WATCH") == "1"
        )
            return;

        app.Lifetime.ApplicationStarted.Register(() =>
        {
            var url = app.Urls.FirstOrDefault(u => u.StartsWith("http", StringComparison.OrdinalIgnoreCase));
            if (string.IsNullOrWhiteSpace(url))
                return;
            try
            {
                Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
            }
            catch
            {
                // Ignore if running in a headless shell without a desktop browser.
            }
        });
    }
}
