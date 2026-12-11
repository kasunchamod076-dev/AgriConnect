using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AdminService.Models;

// One pending request or issued code per account. Never store the code itself.
public class PasswordRecovery
{
    [Key, DatabaseGenerated(DatabaseGeneratedOption.None)]
    public int UserId { get; set; }
    public User User { get; set; } = null!;
    public DateTime RequestedAt { get; set; }

    [MaxLength(64)]
    public string? CodeDigest { get; set; }
    public DateTime? ExpiresAt { get; set; }
}
