using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FarmerService.Models;

// A harvest appears in the public market only while it is available.
public class CropListing
{
    [Key]
    public int Id { get; set; }

    [Required]
    public int FarmerId { get; set; }

    [Required]
    [MaxLength(100)]
    public string CropName { get; set; } = string.Empty;

    [Required]
    [Column(TypeName = "decimal(18,2)")]
    public decimal Quantity { get; set; }

    [Required]
    [MaxLength(20)]
    public string Unit { get; set; } = string.Empty;

    [Required]
    [Column(TypeName = "decimal(18,2)")]
    public decimal PricePerUnit { get; set; }

    [Required]
    [MaxLength(500)]
    public string Description { get; set; } = string.Empty;

    public bool IsAvailable { get; set; } = true;

    public string? ImageData { get; set; }

    [Required]
    public DateTime HarvestDate { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    // Navigation properties

    [ForeignKey("FarmerId")]
    public Farmer Farmer { get; set; } = null!;
}
