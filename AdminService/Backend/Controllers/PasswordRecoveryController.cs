using AdminService.DTOs;
using AdminService.IServices;
using AgriConnect.Contracts.Enums;
using AgriConnect.Hosting;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace AdminService.Controllers;

// Guests can request/redeem. Only a signed-in administrator can see requests or issue a code.
[
    ApiController,
    Route("api/auth/recovery"),
    ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)
]
public class PasswordRecoveryController : ControllerBase
{
    private readonly IPasswordRecoveryService _recovery;

    public PasswordRecoveryController(IPasswordRecoveryService recovery)
    {
        _recovery = recovery;
    }

    [HttpPost("request"), AllowAnonymous, EnableRateLimiting("account-recovery")]
    public async Task<IActionResult> RequestReset([FromBody] RecoveryRequestDto dto)
    {
        await _recovery.RequestAsync(dto);
        return NoContent();
    }

    [HttpGet("pending"), Authorize(Roles = RoleNames.Admin)]
    public async Task<ActionResult<List<PendingRecoveryDto>>> GetPending()
    {
        return Ok(await _recovery.GetPendingAsync());
    }

    [HttpPost("issue"), Authorize(Roles = RoleNames.Admin), EnableRateLimiting("account-recovery")]
    public async Task<ActionResult<IssuedCodeDto>> Issue([FromBody] IssueResetCodeDto dto)
    {
        return Ok(await _recovery.IssueAsync(dto, User.CurrentUser().Id));
    }

    [HttpPost("complete"), AllowAnonymous, EnableRateLimiting("account-recovery")]
    public async Task<IActionResult> Reset([FromBody] ResetPasswordDto dto)
    {
        await _recovery.ResetAsync(dto);
        return NoContent();
    }
}
