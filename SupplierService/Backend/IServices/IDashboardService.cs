using AgriConnect.Contracts.DTOs;
using FarmerService.DTOs;

namespace FarmerService.IServices;

// The controller calls this interface for dashboard; Program.cs selects the implementation.
public interface IDashboardService
{
    Task<FarmerDashboardDto> GetDashboardAsync(int farmerId);
    Task<ReportDto> GetReportAsync();
}
