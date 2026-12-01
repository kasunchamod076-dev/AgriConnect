using System.ComponentModel.DataAnnotations;

namespace AdminService.Models;

// Only a digest of the token identifier is stored; deleting this row signs the user out.
public class Session
{
    [Key, MaxLength(64)]
    public string Digest { get; set; } = "";
    public int UserId { get; set; }
    public User User { get; set; } = null!;
    public DateTime ExpiresAt { get; set; }
}
