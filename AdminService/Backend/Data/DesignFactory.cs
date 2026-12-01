using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace AdminService.Data;

// Used only by dotnet ef to generate SQL Server migrations without starting peers.
public class DesignFactory : IDesignTimeDbContextFactory<AdminDbContext>
{
    public AdminDbContext CreateDbContext(string[] args) =>
        new(
            new DbContextOptionsBuilder<AdminDbContext>()
                .UseSqlServer(
                    "Server=localhost;Database=AgriConnect_AdminDb;User Id=sa;Password=12345678;TrustServerCertificate=true"
                )
                .Options
        );
}
