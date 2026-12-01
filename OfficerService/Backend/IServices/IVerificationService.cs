using AgriConnect.Contracts.DTOs;
using OfficerService.DTOs;

namespace OfficerService.IServices;

// The controller calls this interface for verification; Program.cs selects the implementation.
public interface IVerificationService
{
    Task<List<VerificationDto>> GetVerificationsAsync(
        int? request = null,
        int? farmer = null,
        int? officer = null,
        string? district = null
    );
    Task<VerificationDto> CreateVerificationAsync(CreateVerificationDto dto, UserDto officer);
}
