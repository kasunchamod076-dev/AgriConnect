using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace OfficerService.Data;

// Used only by dotnet ef to generate SQL Server migrations without starting peers.
public class DesignFactory : IDesignTimeDbContextFactory<OfficerDbContext>
{
    public OfficerDbContext CreateDbContext(string[] args) =>
        new(
            new DbContextOptionsBuilder<OfficerDbContext>()
                .UseSqlServer(
                    "Server=localhost;Database=AgriConnect_OfficerDb;User Id=sa;Password=12345678;TrustServerCertificate=true"
                )
                .Options
        );
}
