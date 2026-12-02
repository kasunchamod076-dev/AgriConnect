using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SupplierService.Models;

// One allocation for a chosen quotation tracks the supplier’s delivery.
public class Delivery
{
    public int SupplyRequestId { get; set; }

    [Key]
    public int Id { get; set; }

    [Required]
    public int SupplierId { get; set; }

    [Required]
    public int QuotationId { get; set; }

    [Required]
    public int FarmerId { get; set; }

    [Required]
    [MaxLength(200)]
    public string DeliveryAddress { get; set; } = string.Empty;

    public DateTime PreferredDate { get; set; }

    [MaxLength(100)]
    public string FarmerName { get; set; } = string.Empty;

    [MaxLength(20)]
    public string FarmerPhone { get; set; } = string.Empty;

    [Required]
    [MaxLength(20)]
    [ConcurrencyCheck]
    public string Status { get; set; } = "Pending"; // Pending, Dispatched, InTransit, Delivered
    public DateTime? ShippedAt { get; set; }
    public DateTime? DeliveredAt { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Navigation
    [ForeignKey("SupplierId")]
    public Supplier Supplier { get; set; } = null!;

    [ForeignKey("QuotationId")]
    public Quotation Quotation { get; set; } = null!;
}
