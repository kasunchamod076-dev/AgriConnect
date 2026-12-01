using System.ComponentModel.DataAnnotations;

namespace OfficerService.Models;

// Local profile for the officer who reviews a request or writes advice.
public class Officer
{
    [Key]
    public int Id { get; set; }

    [Required]
    [MaxLength(100)]
    public string FullName { get; set; } = string.Empty;

    [Required]
    [MaxLength(150)]
    public string Email { get; set; } = string.Empty;

    [Required]
    [MaxLength(20)]
    public string Phone { get; set; } = string.Empty;

    [Required]
    [MaxLength(100)]
    public string Region { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Navigation
    public List<Verification> Verifications { get; set; } = new();
    public List<Recommendation> Recommendations { get; set; } = new();
}
