using AgriConnect.Contracts.DTOs;
using AgriConnect.Contracts.Enums;
using AgriConnect.Hosting;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SupplierService.DTOs;
using SupplierService.IServices;

namespace SupplierService.Controllers;

// Only the selected supplier can update a confirmed delivery.
[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = RoleNames.Supplier)]
public class DeliveriesController : ControllerBase
{
    private readonly IDeliveryService _deliveries;
    private readonly ISupplierDashboardService _dashboard;

    public DeliveriesController(IDeliveryService deliveries, ISupplierDashboardService dashboard)
    {
        _deliveries = deliveries;
        _dashboard = dashboard;
    }

    [HttpGet("my-deliveries")]
    public async Task<ActionResult<List<DeliveryDto>>> GetMyDeliveries()
    {
        var result = await _dashboard.GetDashboardAsync(User.CurrentUser());
        return Ok(result.Deliveries);
    }

    [HttpPatch("{id:int}/status")]
    [HttpPut("{id:int}/status")]
    public async Task<IActionResult> UpdateStatus(int id, [FromBody] UpdateDeliveryStatusDto dto)
    {
        var updated = await _deliveries.UpdateStatusAsync(id, dto, User.CurrentUser().Id);
        if (!updated)
            return NotFound(new { message = "Your delivery not found." });
        return NoContent();
    }
}
