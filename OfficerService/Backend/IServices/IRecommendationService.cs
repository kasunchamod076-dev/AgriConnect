using AgriConnect.Contracts.DTOs;
using OfficerService.DTOs;

namespace OfficerService.IServices;

// The controller calls this interface for recommendation; Program.cs selects the implementation.
public interface IRecommendationService
{
    Task<IdResponseDto> CreateRecommendationAsync(CreateRecommendationDto dto, UserDto officer);
    Task<List<RecommendationDto>> GetDistrictRecommendationsAsync(string district);
}
