using AgriConnect.Contracts.DTOs;
using AgriConnect.Hosting;
using FarmerService.Data;
using FarmerService.IServices;
using Microsoft.AspNetCore.Mvc;

namespace FarmerService.Controllers;

// These private actions are for peer services, never for a browser form.
[ApiController]
[Route("internal")]
[ServiceOnly]
[ApiExplorerSettings(IgnoreApi = true)]
public class InternalController : ControllerBase
{
    private readonly ISupplyRequestService _requests;
    private readonly IOrderService _orders;
    private readonly IDashboardService _dashboard;
    private readonly FarmerDbContext _context;

    public InternalController(
        ISupplyRequestService requests,
        IOrderService orders,
        IDashboardService dashboard,
        FarmerDbContext context
    )
    {
        _requests = requests;
        _orders = orders;
        _dashboard = dashboard;
        _context = context;
    }

    [HttpPut("farmer/{id:int}")]
    public async Task<IActionResult> SyncFarmer(int id, [FromBody] UserDto user)
    {
        await _context.EnsureProfileAsync(user);
        await _context.SaveChangesAsync();
        return NoContent();
    }

    [HttpGet("requests")]
    public async Task<ActionResult<List<SupplyRequestDto>>> GetRequests(
        int? id,
        int? farmer,
        int? officer,
        string? district
    )
    {
        var result = await _requests.GetRequestsAsync(id, farmer, officer, district);
        return Ok(result);
    }

    [HttpGet("confirmed")]
    public async Task<ActionResult<bool>> IsConfirmed(int request, int quote)
    {
        var result = await _orders.IsConfirmedAsync(request, quote);
        return Ok(result);
    }

    [HttpGet("report")]
    public async Task<ActionResult<ReportDto>> GetReport()
    {
        var result = await _dashboard.GetReportAsync();
        return Ok(result);
    }
}
