using AgriConnect.Contracts.DTOs;
using FarmerService.DTOs;

namespace FarmerService.IServices;

// The controller calls this interface for crop listing; Program.cs selects the implementation.
public interface ICropListingService
{
    Task<List<CropListingDto>> GetListingsAsync(int? farmerId = null, bool includeUnavailable = false);
    Task<IdResponseDto> CreateListingAsync(CreateCropListingDto dto, UserDto farmer);
    Task<bool> CloseListingAsync(int id, UserDto caller);
    Task<bool> UpdateListingAsync(int id, UpdateCropListingDto dto, UserDto caller);
    Task<bool> DeleteListingAsync(int id, UserDto caller);
    Task<bool> UpdateImageAsync(int id, UserDto caller, string? imageData);
    Task<bool> DeleteImageAsync(int id, UserDto caller);
}
