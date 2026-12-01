using AdminService.IServices;
using AgriConnect.Contracts.DTOs;
using AgriConnect.Contracts.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AdminService.Controllers;

// Each figure comes from the service that owns the underlying records.
[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = RoleNames.Admin)]
public class ReportsController : ControllerBase
{
    private readonly IReportsService _reports;

    public ReportsController(IReportsService reports)
    {
        _reports = reports;
    }

    [HttpGet("system")]
    public async Task<ActionResult<ReportDto>> GetSystemReport()
    {
        var result = await _reports.GetSystemReportAsync();
        return Ok(result);
    }

    [HttpGet("audit-logs")]
    public async Task<ActionResult<List<ActivityDto>>> GetAuditLogs()
    {
        var result = await _reports.GetAuditLogsAsync();
        return Ok(result);
    }

    [HttpGet("all-requests")]
    public async Task<ActionResult<List<SupplyRequestDto>>> GetAllRequests()
    {
        var result = await _reports.GetAllRequestsAsync();
        return Ok(result);
    }

    [HttpGet("all-quotes")]
    public async Task<ActionResult<List<QuotationDto>>> GetAllQuotes()
    {
        var result = await _reports.GetAllQuotesAsync();
        return Ok(result);
    }

    [HttpGet("all-deliveries")]
    public async Task<ActionResult<List<DeliveryDto>>> GetAllDeliveries()
    {
        var result = await _reports.GetAllDeliveriesAsync();
        return Ok(result);
    }
}
