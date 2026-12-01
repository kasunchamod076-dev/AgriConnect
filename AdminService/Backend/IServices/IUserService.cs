using AdminService.DTOs;
using AgriConnect.Contracts.DTOs;

namespace AdminService.IServices;

// The controller calls this interface for user; Program.cs selects the implementation.
public interface IUserService
{
    Task<UserDto> CreateUserAsync(RegisterRequestDto dto, string role, int? adminId);
    Task<List<AccountRowDto>> GetAllUsersAsync(string? role = null);
    Task<UserDto?> GetUserByIdAsync(int id);
    Task<UserDto> UpdateUserAsync(int id, UpdateUserDto dto, int adminId);
    Task<bool> UpdateStatusAsync(int id, bool active, int adminId);
    Task<bool> UpdateProfilePictureAsync(int userId, string? base64Data);
    Task<bool> DeleteProfilePictureAsync(int userId);
    Task<int> GetAssignedOfficerAsync(string district);
    Task<bool> IsUserActiveAsync(int id);
}
