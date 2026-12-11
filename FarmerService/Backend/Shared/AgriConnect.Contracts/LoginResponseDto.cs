namespace AgriConnect.Contracts.DTOs;

// Signed JWT token, expiration window (seconds), and user profile returned on sign-in.
public class LoginResponseDto
{
    public string Token { get; set; } = string.Empty;
    public int ExpiresIn { get; set; }
    public UserDto User { get; set; } = new();
}
