using System.ComponentModel.DataAnnotations;

namespace AdminService.Models;

// Named account roles determine which API actions a user may call.
public class Role
{
    [Key]
    public int Id { get; set; }

    [Required]
    [MaxLength(50)]
    public string Name { get; set; } = string.Empty; // Administrator, Farmer, Supplier, AgricultureOfficer

    [MaxLength(200)]
    public string Description { get; set; } = string.Empty;

    // Navigation
    public List<User> Users { get; set; } = new();
}
