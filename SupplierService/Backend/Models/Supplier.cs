using System.ComponentModel.DataAnnotations;

namespace SupplierService.Models;

// Supplier-side profile for owned stock, quotations and deliveries.
public class Supplier
{
    [Key]
    public int Id { get; set; }

    [Required]
    [MaxLength(100)]
    public string CompanyName { get; set; } = string.Empty;

    [Required]
    [MaxLength(150)]
    public string Email { get; set; } = string.Empty;

    [Required]
    [MaxLength(20)]
    public string Phone { get; set; } = string.Empty;

    [Required]
    [MaxLength(200)]
    public string Address { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Navigation properties
    public List<InventoryItem> InventoryItems { get; set; } = new();
    public List<Quotation> Quotations { get; set; } = new();
    public List<Delivery> Deliveries { get; set; } = new();
}
