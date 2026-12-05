using AgriConnect.Contracts.DTOs;

namespace AdminService.IServices;

// The controller calls this interface for auth; Program.cs selects the implementation.
public interface IAuthService
{
    Task<LoginResponseDto> LoginAsync(LoginRequestDto dto, string? expectedRole = null);
    Task LogoutAsync(string tokenId);
    Task<bool> IsSessionActiveAsync(int userId, string tokenId);
    Task<string> RefreshTokenAsync(int userId);
}
