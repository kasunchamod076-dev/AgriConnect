namespace FarmerService.DTOs;

public class FarmerDashboardDto
{
    public List<RequestProgressDto> Requests { get; set; } = new();
    public List<CropListingDto> Crops { get; set; } = new();
}
