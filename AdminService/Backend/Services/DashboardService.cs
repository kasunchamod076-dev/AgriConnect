using AdminService.IServices;
using AgriConnect.Contracts.DTOs;

namespace AdminService.Services;

// Reuse the same owner-reported metrics for the dashboard and the report.
public class DashboardService : IDashboardService
{
    private readonly IReportsService _reports;

    public DashboardService(IReportsService reports)
    {
        _reports = reports;
    }

    public async Task<List<MetricDto>> GetDashboardAsync()
    {
        var report = await _reports.GetSystemReportAsync();
        return report.Metrics;
    }
}
