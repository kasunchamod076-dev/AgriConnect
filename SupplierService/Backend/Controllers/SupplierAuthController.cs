using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using AgriConnect.Contracts.DTOs;
using AgriConnect.Contracts.Enums;
using AgriConnect.Hosting;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SupplierService.IServices;

namespace SupplierService.Controllers;

// Exposes Supplier-only registration, sign-in, session management, and profile endpoints.
[ApiController]
[Route("api/[controller]")]
public class SupplierAuthController : ControllerBase
{
    private readonly ISupplierAuthService _auth;

    public SupplierAuthController(ISupplierAuthService auth)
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

    [Authorize(Roles = RoleNames.Supplier)]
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

    [Authorize(Roles = RoleNames.Supplier)]
    [HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        var current = User.CurrentUser();
        var tokenId = User.FindFirstValue(JwtRegisteredClaimNames.Jti) ?? "";
        await _auth.LogoutAsync(current.Id, tokenId);
        return NoContent();
    }

    [Authorize(Roles = RoleNames.Supplier)]
    [HttpGet("profile/{id:int}")]
    public async Task<ActionResult<UserDto>> GetProfile(int id)
    {
        var user = User.CurrentUser();
        if (user.Id != id)
            return NotFound(new { message = "Your profile not found." });
        var profile = await _auth.GetProfileAsync(id);
        return Ok(profile);
    }

    [Authorize(Roles = RoleNames.Supplier)]
    [HttpPut("profile/{id:int}")]
    public async Task<ActionResult<UserDto>> UpdateProfile(int id, [FromBody] RegisterRequestDto dto)
    {
        var user = User.CurrentUser();
        if (user.Id != id)
            return Forbid();
        var updated = await _auth.UpdateProfileAsync(id, dto.Name, dto.Email, dto.District, dto.Phone);
        return Ok(updated);
    }

    [Authorize(Roles = RoleNames.Supplier)]
    [HttpPatch("profile/{id:int}/picture")]
    public async Task<IActionResult> UpdatePicture(int id, [FromBody] PicturePayload dto)
    {
        var user = User.CurrentUser();
        if (user.Id != id)
            return Forbid();
        await _auth.UpdateProfilePictureAsync(id, dto.Data);
        return NoContent();
    }

    [Authorize(Roles = RoleNames.Supplier)]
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
