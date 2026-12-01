using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using AgriConnect.Contracts.DTOs;
using AgriConnect.Contracts.Enums;
using AgriConnect.Hosting;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OfficerService.IServices;

namespace OfficerService.Controllers;

// Exposes Agriculture Officer-only registration, sign-in, session management, and profile endpoints.
[ApiController]
[Route("api/[controller]")]
public class OfficerAuthController : ControllerBase
{
    private readonly IOfficerAuthService _auth;

    public OfficerAuthController(IOfficerAuthService auth)
    {
        _auth = auth;
    }

    [AllowAnonymous]
    [HttpPost("login")]
    public async Task<ActionResult<LoginResponseDto>> Login([FromBody] LoginRequestDto dto)
    {
        var result = await _auth.LoginAsync(dto);
        return Ok(result);
    }

    [AllowAnonymous]
    [HttpPost("register")]
    public async Task<ActionResult<UserDto>> Register([FromBody] RegisterRequestDto dto)
    {
        var result = await _auth.RegisterAsync(dto);
        return Ok(result);
    }

    [Authorize(Roles = RoleNames.Officer)]
    [HttpGet("session")]
    public async Task<ActionResult<UserDto>> GetSession()
    {
        var current = User.CurrentUser();
        try
        {
            return Ok(await _auth.GetProfileAsync(current.Id));
        }
        catch
        {
            return Ok(current);
        }
    }

    [Authorize(Roles = RoleNames.Officer)]
    [HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        var current = User.CurrentUser();
        var tokenId = User.FindFirstValue(JwtRegisteredClaimNames.Jti) ?? "";
        await _auth.LogoutAsync(current.Id, tokenId);
        return NoContent();
    }

    [Authorize(Roles = RoleNames.Officer)]
    [HttpGet("profile/{id:int}")]
    public async Task<ActionResult<UserDto>> GetProfile(int id)
    {
        var user = User.CurrentUser();
        if (user.Id != id)
            return NotFound(new { message = "Your profile not found." });
        var profile = await _auth.GetProfileAsync(id);
        return Ok(profile);
    }

    [Authorize(Roles = RoleNames.Officer)]
    [HttpPut("profile/{id:int}")]
    public async Task<ActionResult<UserDto>> UpdateProfile(int id, [FromBody] RegisterRequestDto dto)
    {
        var user = User.CurrentUser();
        if (user.Id != id)
            return Forbid();
        var updated = await _auth.UpdateProfileAsync(id, dto.Name, dto.Email, dto.District, dto.Phone);
        return Ok(updated);
    }

    [Authorize(Roles = RoleNames.Officer)]
    [HttpPatch("profile/{id:int}/picture")]
    public async Task<IActionResult> UpdatePicture(int id, [FromBody] PicturePayload dto)
    {
        var user = User.CurrentUser();
        if (user.Id != id)
            return Forbid();
        await _auth.UpdateProfilePictureAsync(id, dto.Data);
        return NoContent();
    }

    [Authorize(Roles = RoleNames.Officer)]
    [HttpDelete("profile/{id:int}/picture")]
    public async Task<IActionResult> DeletePicture(int id)
    {
        var user = User.CurrentUser();
        if (user.Id != id)
            return Forbid();
        await _auth.UpdateProfilePictureAsync(id, null);
        return NoContent();
    }

    public sealed class PicturePayload
    {
        public string? Data { get; set; }
    }
}
