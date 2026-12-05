using System.ComponentModel.DataAnnotations;

namespace AdminService.DTOs;

// These request and response shapes cross the HTTP boundary, not the database entities.
public class RecoveryRequestDto
{
    [Required, EmailAddress, MaxLength(150)]
    public string Email { get; set; } = string.Empty;
}

public class IssueResetCodeDto
{
    public int UserId { get; set; }

    [Required, MaxLength(100)]
    public string Password { get; set; } = string.Empty;
    public bool Verified { get; set; }
}

public class IssuedCodeDto
{
    public string Code { get; set; } = string.Empty;
    public int ValidMinutes { get; set; }
}

public class ResetPasswordDto : RecoveryRequestDto
{
    [Required, MaxLength(1500)]
    public string Code { get; set; } = string.Empty;

    [Required, MaxLength(72)]
    public string NewPassword { get; set; } = string.Empty;
}

public class PendingRecoveryDto
{
    public int Id { get; set; }
    public string Email { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
}
