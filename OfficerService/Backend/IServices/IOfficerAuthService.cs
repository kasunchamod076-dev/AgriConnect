using AgriConnect.Contracts.DTOs;

namespace OfficerService.IServices;

// Contract for Agriculture Officer authentication, session lifecycle, and profile management.
public interface IOfficerAuthService
{
    Task<LoginResponseDto> LoginAsync(LoginRequestDto dto);
    Task<UserDto> RegisterAsync(RegisterRequestDto dto);
    Task<UserDto> GetProfileAsync(int id);
    Task LogoutAsync(int userId, string tokenId);
    Task<UserDto> UpdateProfileAsync(int id, string name, string email, string district, string phone);
    Task UpdateProfilePictureAsync(int id, string? base64Data);
}
