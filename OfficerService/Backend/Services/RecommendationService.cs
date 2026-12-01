using AgriConnect.Contracts.DTOs;
using AgriConnect.Hosting;
using Microsoft.EntityFrameworkCore;
using OfficerService.Data;
using OfficerService.DTOs;
using OfficerService.IServices;
using OfficerService.Models;

namespace OfficerService.Services;

public class RecommendationService : IRecommendationService
{
    private readonly OfficerDbContext _context;

    public RecommendationService(OfficerDbContext context)
    {
        _context = context;
    }

    public async Task<IdResponseDto> CreateRecommendationAsync(
        CreateRecommendationDto dto,
        UserDto officer
    )
    {
        await _context.EnsureProfileAsync(officer);
        var note = new Recommendation
        {
            OfficerId = officer.Id,
            Title = Rules.Text(dto.Title, 100, "Title"),
            Content = Rules.Text(dto.Content, 1000, "Recommendation"),
        };
        _context.Recommendations.Add(note);
        await _context.SaveChangesAsync();
        return new IdResponseDto { Id = note.Id };
    }

    public async Task<List<RecommendationDto>> GetDistrictRecommendationsAsync(string district)
    {
        // Only show advice for the signed-in user's district.
        return await _context
            .Recommendations.AsNoTracking()
            .Where(n => n.Officer.Region == district)
            .OrderByDescending(n => n.Id)
            .Select(n => new RecommendationDto
            {
                Id = n.Id,
                Title = n.Title,
                Content = n.Content,
                CreatedAt = n.CreatedAt,
                Officer = n.Officer.FullName,
                District = n.Officer.Region,
            })
            .ToListAsync();
    }
}
