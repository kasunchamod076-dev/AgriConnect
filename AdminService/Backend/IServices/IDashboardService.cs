using AgriConnect.Contracts.DTOs;

namespace AdminService.IServices;

// The controller calls this interface for dashboard; Program.cs selects the implementation.
public interface IDashboardService
{
    Task<List<MetricDto>> GetDashboardAsync();
}
