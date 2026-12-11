namespace AgriConnect.Contracts.DTOs;

// Shared authentication and user profile DTOs exchanged between services and clients.
public class UserDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public string District { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string? ProfilePicture { get; set; }
    public string? Token { get; set; }
}

public class RegisterRequestDto
{
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string District { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string? Role { get; set; }
    public string? ProfilePicture { get; set; }
}

public class RoleLoginDto : LoginRequestDto
{
    public string ExpectedRole { get; set; } = string.Empty;
}

public class SessionCheckDto
{
    public int UserId { get; set; }
    public string TokenId { get; set; } = string.Empty;
<<<<<<< HEAD:SupplierService/Backend/Shared/AgriConnect.Contracts/AuthDtos.cs
}
=======
}
>>>>>>> feature/farmers:Backend/Shared/AgriConnect.Contracts/AuthDtos.cs
