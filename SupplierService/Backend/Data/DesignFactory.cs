using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

<<<<<<< HEAD:SupplierService/Backend/Data/DesignFactory.cs
namespace SupplierService.Data;

// Used only by dotnet ef to generate SQL Server migrations without starting peers.
public class DesignFactory : IDesignTimeDbContextFactory<SupplierDbContext>
{
    public SupplierDbContext CreateDbContext(string[] args) =>
        new(
            new DbContextOptionsBuilder<SupplierDbContext>()
                .UseSqlServer(
                    "Server=localhost;Database=AgriConnect_SupplierDb;User Id=sa;Password=12345678;TrustServerCertificate=true"
=======
namespace FarmerService.Data;

// Used only by dotnet ef to generate SQL Server migrations without starting peers.
public class DesignFactory : IDesignTimeDbContextFactory<FarmerDbContext>
{
    public FarmerDbContext CreateDbContext(string[] args) =>
        new(
            new DbContextOptionsBuilder<FarmerDbContext>()
                .UseSqlServer(
                    "Server=DESKTOP-IH4IML5;Database=AgriConnect_FarmerDb;User Id=sa;Password=12345678;TrustServerCertificate=true"
>>>>>>> feature/farmers:Backend/Data/DesignFactory.cs
                )
                .Options
        );
}
