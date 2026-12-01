using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace OfficerService.Models;

// District advice includes its author so farmers can identify its source.
public class Recommendation
{
    [Key]
    public int Id { get; set; }

    [Required]
    public int OfficerId { get; set; }

    [Required]
    [MaxLength(100)]
    public string Title { get; set; } = string.Empty;

    [Required]
    [MaxLength(1000)]
    public string Content { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Navigation
    [ForeignKey("OfficerId")]
    public Officer Officer { get; set; } = null!;
}
