using AgriConnect.Contracts.DTOs;

namespace SupplierService.IServices;

// Contract for Supplier authentication, session lifecycle, and profile management.
public interface ISupplierAuthService
{
    Task<LoginResponseDto> LoginAsync(LoginRequestDto dto);
    Task<UserDto> RegisterAsync(RegisterRequestDto dto);
    Task<UserDto> GetProfileAsync(int id);
    Task LogoutAsync(int userId, string tokenId);
    Task<UserDto> UpdateProfileAsync(int id, string name, string email, string district, string phone);
    Task UpdateProfilePictureAsync(int id, string? base64Data);
}
