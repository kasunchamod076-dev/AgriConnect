using AgriConnect.Contracts.DTOs;
using AgriConnect.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SupplierService.Data;
using SupplierService.IServices;

namespace SupplierService.Controllers;

// These private actions are for peer services, never for a browser form.
[ApiController]
[Route("internal")]
[ServiceOnly]
[ApiExplorerSettings(IgnoreApi = true)]
public class InternalController : ControllerBase
{
    private readonly IQuotationService _quotes;
    private readonly IDeliveryService _deliveries;
    private readonly ISupplierDashboardService _dashboard;
    private readonly SupplierDbContext _context;

    public InternalController(
        IQuotationService quotes,
        IDeliveryService deliveries,
        ISupplierDashboardService dashboard,
        SupplierDbContext context
    )
    {
        _quotes = quotes;
        _deliveries = deliveries;
        _dashboard = dashboard;
        _context = context;
    }

    [HttpPut("supplier/{id:int}")]
    public async Task<IActionResult> SyncSupplier(int id, [FromBody] UserDto user)
    {
        await _context.EnsureProfileAsync(user);
        await _context.SaveChangesAsync();
        return NoContent();
    }

    [HttpGet("quotes")]
    public async Task<ActionResult<List<QuotationDto>>> GetQuotes(
        int? request,
        int? farmer,
        string? district
    )
    {
        var result = await _quotes.GetQuotationsAsync(request, farmer, district);
        return Ok(result);
    }

    [HttpGet("deliveries")]
    public async Task<ActionResult<List<DeliveryDto>>> GetDeliveries(int? farmer, int? request)
    {
        var result = await _deliveries.GetDeliveriesAsync(farmer, request: request);
        return Ok(result);
    }

    [HttpGet("inventory/stock")]
    public async Task<ActionResult<int>> GetStock(int supplierId, string productName, string unit)
    {
        var item = await _context.InventoryItems.AsNoTracking()
            .FirstOrDefaultAsync(i => i.SupplierId == supplierId
                && i.ProductName.ToLower() == productName.ToLower()
                && i.Unit == unit);
        return Ok(item?.Quantity ?? 0);
    }

    [HttpPost("allocate")]
    public async Task<ActionResult<DeliveryDto>> Allocate([FromBody] AllocationDto dto)
    {
        var result = await _deliveries.AllocateAsync(dto);
        return Ok(result);
    }

    [HttpGet("report")]
    public async Task<ActionResult<ReportDto>> GetReport()
    {
        var result = await _dashboard.GetReportAsync();
        return Ok(result);
    }
}
