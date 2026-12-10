using AgriConnect.Contracts.DTOs;
using SupplierService.DTOs;

namespace SupplierService.IServices;

// The controller calls this interface for supplier dashboard; Program.cs selects the implementation.
public interface ISupplierDashboardService
{
    Task<SupplierDashboardDto> GetDashboardAsync(UserDto user);
    Task<ReportDto> GetReportAsync();
}
