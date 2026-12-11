using AgriConnect.Contracts.Enums;
using AgriConnect.Hosting;
using FarmerService.DTOs;
using FarmerService.IServices;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FarmerService.Controllers;

// Gather only the signed-in farmer’s requests, offers and harvests.
[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = RoleNames.Farmer)]
public class FarmerDashboardController : ControllerBase
{
    private readonly IDashboardService _dashboard;

    public FarmerDashboardController(IDashboardService dashboard)
    {
        _dashboard = dashboard;
    }

    [HttpGet]
    public async Task<ActionResult<FarmerDashboardDto>> GetDashboard()
    {
        var result = await _dashboard.GetDashboardAsync(User.CurrentUser().Id);
        return Ok(result);
    }
}
