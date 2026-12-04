using AgriConnect.Contracts.Enums;
using AgriConnect.Hosting;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SupplierService.DTOs;
using SupplierService.IServices;

namespace SupplierService.Controllers;

// Show district requests and the supplier’s own inventory and deliveries.
[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = RoleNames.Supplier)]
public class SupplierDashboardController : ControllerBase
{
    private readonly ISupplierDashboardService _dashboard;

    public SupplierDashboardController(ISupplierDashboardService dashboard)
    {
        _dashboard = dashboard;
    }

    [HttpGet]
    public async Task<ActionResult<SupplierDashboardDto>> GetDashboard()
    {
        var result = await _dashboard.GetDashboardAsync(User.CurrentUser());
        return Ok(result);
    }
}
