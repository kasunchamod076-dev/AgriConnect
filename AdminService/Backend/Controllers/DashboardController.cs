using AdminService.IServices;
using AgriConnect.Contracts.DTOs;
using AgriConnect.Contracts.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AdminService.Controllers;

// Use the report service for platform totals; do not query the other databases.
[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = RoleNames.Admin)]
public class DashboardController : ControllerBase
{
    private readonly IDashboardService _dashboard;

    public DashboardController(IDashboardService dashboard)
    {
        _dashboard = dashboard;
    }

    [HttpGet]
    public async Task<ActionResult<List<MetricDto>>> GetDashboard()
    {
        var result = await _dashboard.GetDashboardAsync();
        return Ok(result);
    }
}
