using AgriConnect.Contracts.DTOs;
using FarmerService.DTOs;

namespace FarmerService.IServices;

// The controller calls this interface for supply request; Program.cs selects the implementation.
public interface ISupplyRequestService
{
    Task<List<SupplyRequestDto>> GetRequestsAsync(
        int? id = null,
        int? farmer = null,
        int? officer = null,
        string? district = null
    );
    Task<SupplyRequestDto> CreateRequestAsync(CreateSupplyRequestDto dto, UserDto farmer);
    Task<List<RequestProgressDto>> GetFarmerRequestsAsync(int farmerId);
}
