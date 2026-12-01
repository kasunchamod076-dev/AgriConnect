using AdminService.DTOs;
using AdminService.IServices;
using AgriConnect.Contracts.DTOs;
using AgriConnect.Contracts.Enums;
using AgriConnect.Hosting;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AdminService.Controllers;

// Only administrators manage accounts and change who can sign in.
[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = RoleNames.Admin)]
public class UsersController : ControllerBase
{
    private readonly IUserService _users;
    private readonly IAuthService _auth;

    public UsersController(IUserService users, IAuthService auth)
    {
        _users = users;
        _auth = auth;
    }

    [HttpGet]
    [Authorize(Roles = RoleNames.Admin)]
    public async Task<ActionResult<List<AccountRowDto>>> GetUsers([FromQuery] string? role = null)
    {
        var result = await _users.GetAllUsersAsync(role);
        return Ok(result);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<UserDto>> GetUser(int id)
    {
        var current = User.CurrentUser();
        if (current.Role != RoleNames.Admin && current.Id != id)
            return Forbid();
        var user = await _users.GetUserByIdAsync(id);
        if (user == null)
            return NotFound(new { message = "Account not found." });
        return Ok(user);
    }

    [HttpPost]
    [Authorize(Roles = RoleNames.Admin)]
    public async Task<ActionResult<UserDto>> Create([FromBody] CreateUserDto dto)
    {
        var result = await _users.CreateUserAsync(dto, dto.Role ?? RoleNames.Farmer, User.CurrentUser().Id);
        return Ok(result);
    }

    [HttpPatch("{id:int}/status")]
    [Authorize(Roles = RoleNames.Admin)]
    public async Task<IActionResult> UpdateStatus(int id, [FromBody] UserStatusDto dto)
    {
        var updated = await _users.UpdateStatusAsync(id, dto.Active, User.CurrentUser().Id);
        if (!updated)
            return NotFound(new { message = "Account not found." });
        return NoContent();
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<UserDto>> UpdateUser(int id, [FromBody] UpdateUserDto dto)
    {
        var current = User.CurrentUser();
        if (current.Role != RoleNames.Admin && current.Id != id)
            return Forbid();
        var result = await _users.UpdateUserAsync(id, dto, current.Id);
        if (current.Id == id)
        {
            try
            {
                result.Token = await _auth.RefreshTokenAsync(id);
            }
            catch { }
        }
        return Ok(result);
    }

    [HttpPatch("{id:int}/profile-picture")]
    public async Task<IActionResult> UpdateProfilePicture(int id, [FromBody] ProfilePictureDto dto)
    {
        var current = User.CurrentUser();
        if (current.Role != RoleNames.Admin && current.Id != id)
            return Forbid();
        var updated = await _users.UpdateProfilePictureAsync(id, dto.Data);
        if (!updated)
            return NotFound(new { message = "Account not found." });
        return NoContent();
    }

    [HttpDelete("{id:int}/profile-picture")]
    public async Task<IActionResult> DeleteProfilePicture(int id)
    {
        var current = User.CurrentUser();
        if (current.Role != RoleNames.Admin && current.Id != id)
            return Forbid();
        var updated = await _users.DeleteProfilePictureAsync(id);
        if (!updated)
            return NotFound(new { message = "Account not found." });
        return NoContent();
    }

    [HttpPatch("me/profile-picture")]
    public async Task<IActionResult> UpdateMyProfilePicture([FromBody] ProfilePictureDto dto)
    {
        var current = User.CurrentUser();
        var updated = await _users.UpdateProfilePictureAsync(current.Id, dto.Data);
        if (!updated)
            return NotFound(new { message = "Account not found." });
        return NoContent();
    }

    [HttpDelete("me/profile-picture")]
    public async Task<IActionResult> DeleteMyProfilePicture()
    {
        var current = User.CurrentUser();
        var updated = await _users.DeleteProfilePictureAsync(current.Id);
        if (!updated)
            return NotFound(new { message = "Account not found." });
        return NoContent();
    }
}
