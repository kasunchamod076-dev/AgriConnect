using AgriConnect.Contracts.DTOs;
using OfficerService.DTOs;

namespace OfficerService.IServices;

// The controller calls this interface for officer dashboard; Program.cs selects the implementation.
public interface IOfficerDashboardService
{
    Task<OfficerDashboardDto> GetDashboardAsync(UserDto officer);
    Task<List<AssignedFarmerDto>> GetAssignedFarmersAsync(UserDto officer);
    Task<ReportDto> GetReportAsync();
}
