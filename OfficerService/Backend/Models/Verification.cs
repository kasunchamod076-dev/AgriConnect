using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace OfficerService.Models;

// Final decision and eligible quotations for one assigned supply request.
public class Verification
{
    public int FarmerId { get; set; }

    [MaxLength(80)]
    public string District { get; set; } = "";

    // Frozen at decision time: later quotations cannot become eligible.
    public string ApprovedQuotationIds { get; set; } = "[]";

    [Key]
    public int Id { get; set; }

    [Required]
    public int OfficerId { get; set; }

    [Required]
    public int SupplyRequestId { get; set; }

    [Required]
    [MaxLength(20)]
    public string Status { get; set; } = "Pending"; // Pending, Approved, Rejected

    [Required]
    [MaxLength(500)]
    public string Remarks { get; set; } = string.Empty;

    [Required]
    [MaxLength(50)]
    public string ComplianceStatus { get; set; } = "Compliant"; // Compliant, NonCompliant, Conditional
    public DateTime VerifiedAt { get; set; } = DateTime.UtcNow;

    // Navigation
    [ForeignKey("OfficerId")]
    public Officer Officer { get; set; } = null!;
}
