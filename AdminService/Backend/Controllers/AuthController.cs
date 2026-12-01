using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using AdminService.IServices;
using AgriConnect.Contracts.DTOs;
using AgriConnect.Hosting;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AdminService.Controllers;

// Issue and revoke sessions for the real platform accounts.
[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _auth;
    private readonly IUserService _users;

    public AuthController(IAuthService auth, IUserService users)
    {
        _auth = auth;
        _users = users;
    }

    [AllowAnonymous]
    [HttpPost("login")]
    public async Task<ActionResult<LoginResponseDto>> Login([FromBody] LoginRequestDto dto)
    {
        var result = await _auth.LoginAsync(dto, AgriConnect.Contracts.Enums.RoleNames.Admin);
        return Ok(result);
    }

    [AllowAnonymous]
    [HttpPost("register")]
    public async Task<ActionResult<UserDto>> Register([FromBody] RegisterRequestDto dto)
    {
        if (!string.IsNullOrWhiteSpace(dto.Role) && dto.Role != AgriConnect.Contracts.Enums.RoleNames.Admin)
            throw new Problem(400, "Only Administrator accounts can be created in AdminService.");
        var result = await _users.CreateUserAsync(dto, AgriConnect.Contracts.Enums.RoleNames.Admin, null);
        return Ok(result);
    }

    [Authorize(Roles = AgriConnect.Contracts.Enums.RoleNames.Admin)]
    [HttpGet("session")]
    public async Task<ActionResult<UserDto>> GetSession()
    {
        var current = User.CurrentUser();
        var user = await _users.GetUserByIdAsync(current.Id);
        return Ok(user ?? current);
    }

    [Authorize(Roles = AgriConnect.Contracts.Enums.RoleNames.Admin)]
    [HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        await _auth.LogoutAsync(User.FindFirstValue(JwtRegisteredClaimNames.Jti)!);
        return NoContent();
    }
}
