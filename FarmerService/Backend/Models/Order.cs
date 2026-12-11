using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FarmerService.Models;

// A confirmed choice stores the frozen quotation and server-checked amount.
public class Order
{
    public int QuotationId { get; set; }

    [Key]
    public int Id { get; set; }

    [Required]
    public int SupplyRequestId { get; set; }

    [Required]
    public int FarmerId { get; set; }

    [Required]
    public int SupplierId { get; set; }

    [Required]
    [Column(TypeName = "decimal(18,2)")]
    public decimal TotalAmount { get; set; }

    [Required]
    [MaxLength(20)]
    public string Status { get; set; } = "Pending";

    public DateTime? ConfirmedAt { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Navigation properties

    [ForeignKey("SupplyRequestId")]
    public SupplyRequest SupplyRequest { get; set; } = null!;

    [ForeignKey("FarmerId")]
    public Farmer Farmer { get; set; } = null!;
}
