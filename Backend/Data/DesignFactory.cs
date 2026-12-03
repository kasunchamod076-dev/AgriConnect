using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace FarmerService.Data;

// Used only by dotnet ef to generate SQL Server migrations without starting peers.
public class DesignFactory : IDesignTimeDbContextFactory<FarmerDbContext>
{
    public FarmerDbContext CreateDbContext(string[] args) =>
        new(
            new DbContextOptionsBuilder<FarmerDbContext>()
                .UseSqlServer(
                    "Server=DESKTOP-IH4IML5;Database=AgriConnect_FarmerDb;User Id=sa;Password=12345678;TrustServerCertificate=true"
                )
                .Options
        );
}
