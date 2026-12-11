using AgriConnect.Contracts.DTOs;
using AgriConnect.Contracts.Enums;
using AgriConnect.Hosting;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OfficerService.DTOs;
using OfficerService.IServices;

namespace OfficerService.Controllers;

// Farmers read district advice; officers publish it.
[ApiController]
[Route("api/[controller]")]
public class RecommendationsController : ControllerBase
{
    private readonly IRecommendationService _recommendations;

    public RecommendationsController(IRecommendationService recommendations)
    {
        _recommendations = recommendations;
    }

    [Authorize(Roles = RoleNames.Officer + "," + RoleNames.Farmer)]
    [HttpGet]
    public async Task<ActionResult<List<RecommendationDto>>> GetDistrictAdvice()
    {
        var result = await _recommendations.GetDistrictRecommendationsAsync(
            User.CurrentUser().District
        );
        return Ok(result);
    }

    [Authorize(Roles = RoleNames.Officer)]
    [HttpPost]
    public async Task<ActionResult<IdResponseDto>> Create([FromBody] CreateRecommendationDto dto)
    {
        var result = await _recommendations.CreateRecommendationAsync(dto, User.CurrentUser());
        return Ok(result);
    }
}
