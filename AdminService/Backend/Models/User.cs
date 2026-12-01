using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AdminService.Models;

// The Admin database owns the account, role, contact details and password hash.
public class User
{
    [MaxLength(80)]
    public string District { get; set; } = "";

    [MaxLength(20)]
    public string Phone { get; set; } = "";

    [Key]
    public int Id { get; set; }

    [Required]
    [MaxLength(100)]
    public string Username { get; set; } = string.Empty;

    [Required]
    [EmailAddress]
    [MaxLength(150)]
    public string Email { get; set; } = string.Empty;

    [Required]
    public string PasswordHash { get; set; } = string.Empty;

    [Required]
    public int RoleId { get; set; }

    [ForeignKey("RoleId")]
    public Role Role { get; set; } = null!;

    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public string? ProfilePicture { get; set; }

    // Navigation
    public List<AuditLog> AuditLogs { get; set; } = new();
}
