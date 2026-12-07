using AgriConnect.Contracts.DTOs;
using AgriConnect.Contracts.Enums;
using AgriConnect.Hosting;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OfficerService.DTOs;
using OfficerService.IServices;

namespace OfficerService.Controllers;

// The assigned officer records one final decision for a request.
[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = RoleNames.Officer)]
public class VerificationsController : ControllerBase
{
    private readonly IVerificationService _verifications;

    public VerificationsController(IVerificationService verifications)
    {
        _verifications = verifications;
    }

    [HttpGet("my-verifications")]
    public async Task<ActionResult<List<VerificationDto>>> GetMyVerifications()
    {
        var result = await _verifications.GetVerificationsAsync(officer: User.CurrentUser().Id);
        return Ok(result);
    }

    [HttpPost]
    public async Task<ActionResult<VerificationDto>> Create([FromBody] CreateVerificationDto dto)
    {
        var result = await _verifications.CreateVerificationAsync(dto, User.CurrentUser());
        return Ok(result);
    }
}
