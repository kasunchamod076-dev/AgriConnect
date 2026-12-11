using Microsoft.EntityFrameworkCore;

namespace AdminService.Data;

// Ensure local schema compatibility without seeding any demo or hardcoded accounts.
public static class AccountSetup
{
    public static async Task SeedAsync(WebApplication app)
    {
        using var scope = app.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AdminDbContext>();
        if (db.Database.IsSqlite())
        {
            await db.Database.ExecuteSqlRawAsync(
                """
                CREATE TABLE IF NOT EXISTS "PasswordRecoveries" (
                    "UserId" INTEGER NOT NULL PRIMARY KEY REFERENCES "Users" ("Id") ON DELETE CASCADE,
                    "RequestedAt" TEXT NOT NULL, "CodeDigest" TEXT NULL, "ExpiresAt" TEXT NULL
                );
                """
            );
        }
    }
}
