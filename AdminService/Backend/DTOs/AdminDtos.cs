using AgriConnect.Contracts.DTOs;

namespace AdminService.DTOs;

// These request and response shapes cross the HTTP boundary, not the database entities.
public class CreateUserDto : RegisterRequestDto
{
}

public class UpdateUserDto
{
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string District { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string? Role { get; set; }
}

public class UserStatusDto
{
    [System.Text.Json.Serialization.JsonRequired]
    public bool Active { get; set; }
}

public class AccountRowDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public string District { get; set; } = string.Empty;
    public string? Phone { get; set; }
    public bool IsActive { get; set; }
    public string? ProfilePicture { get; set; }
}

public class ProfilePictureDto
{
    public string? Data { get; set; }
}

public class SetupDto
{
    public string[] Districts { get; set; } = Array.Empty<string>();
    public string[] Units { get; set; } = Array.Empty<string>();
}
