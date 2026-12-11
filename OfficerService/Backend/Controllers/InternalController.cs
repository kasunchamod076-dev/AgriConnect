using AgriConnect.Contracts.DTOs;
using AgriConnect.Hosting;
using Microsoft.AspNetCore.Mvc;
using OfficerService.Data;
using OfficerService.IServices;

namespace OfficerService.Controllers;

// These private actions are for peer services, never for a browser form.
[ApiController]
[Route("internal")]
[ServiceOnly]
[ApiExplorerSettings(IgnoreApi = true)]
public class InternalController : ControllerBase
{
    private readonly IVerificationService _verifications;
    private readonly IOfficerDashboardService _dashboard;
    private readonly OfficerDbContext _context;

    public InternalController(
        IVerificationService verifications,
        IOfficerDashboardService dashboard,
        OfficerDbContext context
    )
    {
        _verifications = verifications;
        _dashboard = dashboard;
        _context = context;
    }

    [HttpPut("officer/{id:int}")]
    public async Task<IActionResult> SyncOfficer(int id, [FromBody] UserDto user)
    {
        await _context.EnsureProfileAsync(user);
        await _context.SaveChangesAsync();
        return NoContent();
    }

    [HttpGet("decisions")]
    public async Task<ActionResult<List<VerificationDto>>> GetDecisions(
        int? request,
        int? farmer,
        int? officer,
        string? district
    )
    {
        var result = await _verifications.GetVerificationsAsync(request, farmer, officer, district);
        return Ok(result);
    }

    [HttpGet("report")]
    public async Task<ActionResult<ReportDto>> GetReport()
    {
        var result = await _dashboard.GetReportAsync();
        return Ok(result);
    }
}
