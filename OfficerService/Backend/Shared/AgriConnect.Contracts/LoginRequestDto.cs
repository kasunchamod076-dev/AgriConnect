namespace AgriConnect.Contracts.DTOs;

// Credentials submitted by a user on any service's login screen.
public class LoginRequestDto
{
    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
}
