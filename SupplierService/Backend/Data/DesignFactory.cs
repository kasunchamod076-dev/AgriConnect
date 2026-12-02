using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace SupplierService.Data;

// Used only by dotnet ef to generate SQL Server migrations without starting peers.
public class DesignFactory : IDesignTimeDbContextFactory<SupplierDbContext>
{
    public SupplierDbContext CreateDbContext(string[] args) =>
        new(
            new DbContextOptionsBuilder<SupplierDbContext>()
                .UseSqlServer(
                    "Server=localhost;Database=AgriConnect_SupplierDb;User Id=sa;Password=12345678;TrustServerCertificate=true"
                )
                .Options
        );
}
