namespace AgriConnect.Contracts.DTOs;

// Standard error payload returned by ApiErrorMiddleware and validation filters.
public class ErrorResponseDto
{
    public string Message { get; set; } = string.Empty;
}
