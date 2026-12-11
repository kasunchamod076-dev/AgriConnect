using AgriConnect.Contracts.DTOs;

namespace FarmerService.IServices;

// Contract for Farmer authentication, session lifecycle, and profile management.
public interface IFarmerAuthService
{
    Task<LoginResponseDto> LoginAsync(LoginRequestDto dto);
    Task<UserDto> RegisterAsync(RegisterRequestDto dto);
    Task<UserDto> GetProfileAsync(int id);
    Task LogoutAsync(int userId, string tokenId);
    Task<UserDto> UpdateProfileAsync(int id, string name, string email, string district, string phone);
    Task UpdateProfilePictureAsync(int id, string? base64Data);
}
