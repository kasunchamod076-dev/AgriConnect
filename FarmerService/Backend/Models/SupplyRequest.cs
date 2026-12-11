using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FarmerService.Models;

// One requested item with its farmer, delivery location and assigned officer.
public class SupplyRequest
{
    [MaxLength(80)]
    public string District { get; set; } = "";
    public int AssignedOfficerId { get; set; }

    [Key]
    public int Id { get; set; }

    [Required]
    public int FarmerId { get; set; }

    [Required]
    [MaxLength(100)]
    public string ItemName { get; set; } = string.Empty;

    [Required]
    public int Quantity { get; set; }

    [Required]
    [MaxLength(20)]
    public string Unit { get; set; } = string.Empty;

    [Required]
    [MaxLength(200)]
    public string DeliveryLocation { get; set; } = string.Empty;

    [Required]
    public DateTime PreferredDate { get; set; }

    [Required]
    [MaxLength(20)]
    public string Status { get; set; } = "Submitted";

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Navigation properties

    [ForeignKey("FarmerId")]
    public Farmer Farmer { get; set; } = null!;

    public List<Order> Orders { get; set; } = new();
}
