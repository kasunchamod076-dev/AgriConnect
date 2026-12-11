using AdminService.DTOs;

namespace AdminService.IServices;

// The controller calls this interface for password recovery; Program.cs selects the implementation.
public interface IPasswordRecoveryService
{
    Task RequestAsync(RecoveryRequestDto dto);
    Task<List<PendingRecoveryDto>> GetPendingAsync();
    Task<IssuedCodeDto> IssueAsync(IssueResetCodeDto dto, int adminId);
    Task ResetAsync(ResetPasswordDto dto);
}
