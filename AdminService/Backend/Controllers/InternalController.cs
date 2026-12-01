using AdminService.IServices;
using AgriConnect.Contracts.DTOs;
using AgriConnect.Contracts.Enums;
using AgriConnect.Hosting;
using Microsoft.AspNetCore.Mvc;

namespace AdminService.Controllers;

// These private actions are for peer services, never for a browser form.
[ApiController]
[Route("internal")]
[ServiceOnly]
[ApiExplorerSettings(IgnoreApi = true)]
public class InternalController : ControllerBase
{
    private readonly IAuthService _auth;
    private readonly IUserService _users;

    public InternalController(IAuthService auth, IUserService users)
    {
        _auth = auth;
        _users = users;
    }

    [HttpPost("session")]
    public async Task<ActionResult<bool>> CheckSession([FromBody] SessionCheckDto dto)
    {
        var result = await _auth.IsSessionActiveAsync(dto.UserId, dto.TokenId);
        return Ok(result);
    }

    [HttpPost("login")]
    public async Task<ActionResult<LoginResponseDto>> Login([FromBody] RoleLoginDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.ExpectedRole))
            throw new Problem(400, "Expected role is required for service login.");
        var result = await _auth.LoginAsync(dto, dto.ExpectedRole);
        return Ok(result);
    }

    [HttpPost("register-farmer")]
    public async Task<ActionResult<UserDto>> RegisterFarmer([FromBody] RegisterRequestDto dto)
    {
        var result = await _users.CreateUserAsync(dto, RoleNames.Farmer, null);
        return Ok(result);
    }

    [HttpPost("register-supplier")]
    public async Task<ActionResult<UserDto>> RegisterSupplier([FromBody] RegisterRequestDto dto)
    {
        var result = await _users.CreateUserAsync(dto, RoleNames.Supplier, null);
        return Ok(result);
    }

    [HttpPost("register-officer")]
    public async Task<ActionResult<UserDto>> RegisterOfficer([FromBody] RegisterRequestDto dto)
    {
        var result = await _users.CreateUserAsync(dto, RoleNames.Officer, null);
        return Ok(result);
    }

    [HttpPost("logout")]
    public async Task<IActionResult> Logout([FromBody] SessionCheckDto dto)
    {
        await _auth.LogoutAsync(dto.TokenId);
        return NoContent();
    }

    [HttpPut("update-user/{id:int}")]
    public async Task<ActionResult<UserDto>> UpdateUser(int id, [FromBody] AdminService.DTOs.UpdateUserDto dto)
    {
        var result = await _users.UpdateUserAsync(id, dto, id);
        try
        {
            result.Token = await _auth.RefreshTokenAsync(id);
        }
        catch { }
        return Ok(result);
    }

    [HttpPut("update-user/{id:int}/picture")]
    public async Task<IActionResult> UpdateProfilePicture(int id, [FromBody] AdminService.DTOs.ProfilePictureDto dto)
    {
        var ok = await _users.UpdateProfilePictureAsync(id, dto.Data);
        return ok ? NoContent() : NotFound();
    }

    [HttpGet("officer")]
    public async Task<ActionResult<int>> FindOfficer(string district)
    {
        var result = await _users.GetAssignedOfficerAsync(district);
        return Ok(result);
    }

    [HttpGet("active/{id:int}")]
    public async Task<ActionResult<bool>> IsActive(int id)
    {
        var result = await _users.IsUserActiveAsync(id);
        return Ok(result);
    }

    [HttpGet("user/{id:int}")]
    public async Task<ActionResult<UserDto>> GetUser(int id)
    {
        var user = await _users.GetUserByIdAsync(id);
        if (user == null)
            return NotFound();
        return Ok(user);
    }
}
