namespace FarmerService.DTOs;

public class CropListingDto
{
    public int Id { get; set; }
    public string CropName { get; set; } = string.Empty;
    public decimal Quantity { get; set; }
    public string Unit { get; set; } = string.Empty;
    public decimal PricePerUnit { get; set; }
    public DateTime HarvestDate { get; set; }
    public bool IsAvailable { get; set; }
    public string Description { get; set; } = string.Empty;
    public string FarmerName { get; set; } = string.Empty;
    public string District { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string? ImageData { get; set; }
}

public class CreateCropListingDto
{
    public string CropName { get; set; } = string.Empty;
    public decimal Quantity { get; set; }
    public string Unit { get; set; } = string.Empty;
    public decimal PricePerUnit { get; set; }
    public DateTime HarvestDate { get; set; }
    public string? Description { get; set; }
    public string? ImageData { get; set; }
}

public class UpdateCropListingDto
{
    public string? CropName { get; set; }
    public decimal? Quantity { get; set; }
    public string? Unit { get; set; }
    public decimal? PricePerUnit { get; set; }
    public DateTime? HarvestDate { get; set; }
    public string? Description { get; set; }
    public bool? IsAvailable { get; set; }
    public string? ImageData { get; set; }
}

public class CropImageDto
{
    public string? Data { get; set; }
}
