using AgriConnect.Contracts.Enums;
using AgriConnect.Hosting;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OfficerService.DTOs;
using OfficerService.IServices;

namespace OfficerService.Controllers;

// Read only the officer’s assigned requests and review history.
[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = RoleNames.Officer)]
public class OfficerDashboardController : ControllerBase
{
    private readonly IOfficerDashboardService _dashboard;

    public OfficerDashboardController(IOfficerDashboardService dashboard)
    {
        _dashboard = dashboard;
    }

    [HttpGet("assigned-farmers")]
    public async Task<ActionResult<List<AssignedFarmerDto>>> GetAssignedFarmers()
    {
        return Ok(await _dashboard.GetAssignedFarmersAsync(User.CurrentUser()));
    }

    [HttpGet]
    public async Task<ActionResult<OfficerDashboardDto>> GetDashboard()
    {
        var result = await _dashboard.GetDashboardAsync(User.CurrentUser());
        return Ok(result);
    }
}
