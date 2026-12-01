using System.Security.Cryptography;
using System.Text;
using AdminService.Data;
using AdminService.DTOs;
using AdminService.IServices;
using AdminService.Models;
using AgriConnect.Contracts.Enums;
using AgriConnect.Hosting;
using Microsoft.EntityFrameworkCore;

namespace AdminService.Services;

// An administrator verifies the person offline. The database stores only a one-time code's hash.
public class PasswordRecoveryService : IPasswordRecoveryService
{
    private const int Minutes = 15;
    private readonly AdminDbContext _context;

    public PasswordRecoveryService(AdminDbContext context)
    {
        _context = context;
    }

    public async Task RequestAsync(RecoveryRequestDto dto)
    {
        var email = dto.Email.Trim().ToLowerInvariant();
        int? userId = await _context
            .Users.Where(u => u.Email == email && u.IsActive && u.Role.Name != RoleNames.Admin)
            .Select(u => (int?)u.Id)
            .SingleOrDefaultAsync();
        if (userId == null)
            return; // All public requests receive the same response.
        var now = DateTime.UtcNow;
        var requests = _context.PasswordRecoveries.Where(r => r.UserId == userId.Value);
        if (await requests.AnyAsync())
        {
            // Asking again cannot invalidate a code that was just given to the real account holder.
            await requests
                .Where(r =>
                    r.ExpiresAt <= now || (r.CodeDigest == null && r.RequestedAt < now.AddDays(-1))
                )
                .ExecuteUpdateAsync(u =>
                    u.SetProperty(r => r.RequestedAt, now)
                        .SetProperty(r => r.CodeDigest, (string?)null)
                        .SetProperty(r => r.ExpiresAt, (DateTime?)null)
                );
            return;
        }
        _context.PasswordRecoveries.Add(
            new PasswordRecovery { UserId = userId.Value, RequestedAt = now }
        );
        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            if (!await requests.AnyAsync())
                throw;
        } // Two simultaneous requests need just one record.
    }

    public Task<List<PendingRecoveryDto>> GetPendingAsync()
    {
        DateTime cutoff = DateTime.UtcNow.AddDays(-1);
        return _context
            .PasswordRecoveries.Where(r =>
                r.CodeDigest == null
                && r.RequestedAt >= cutoff
                && r.User.IsActive
                && r.User.Role.Name != RoleNames.Admin
            )
            .OrderBy(r => r.RequestedAt)
            .Select(r => new PendingRecoveryDto
            {
                Id = r.UserId,
                Name = r.User.Username,
                Email = r.User.Email,
            })
            .ToListAsync();
    }

    public async Task<IssuedCodeDto> IssueAsync(IssueResetCodeDto dto, int adminId)
    {
        Rules.Need(dto.Verified, "Verify the account holder in person before issuing a code.");
        var admin = await _context
            .Users.AsNoTracking()
            .SingleOrDefaultAsync(u =>
                u.Id == adminId && u.IsActive && u.Role.Name == RoleNames.Admin
            );
        if (admin == null || !AuthService.PasswordMatches(admin, dto.Password))
            throw new Problem(403, "Administrator verification failed.");
        var code = Convert.ToHexString(RandomNumberGenerator.GetBytes(24));
        var digest = Digest(code);
        var now = DateTime.UtcNow;
        var expires = now.AddMinutes(Minutes);
        await using var tx = await _context.Database.BeginTransactionAsync();
        var updated = await _context
            .PasswordRecoveries.Where(r =>
                r.UserId == dto.UserId
                && r.CodeDigest == null
                && r.RequestedAt >= now.AddDays(-1)
                && r.User.IsActive
                && r.User.Role.Name != RoleNames.Admin
            )
            .ExecuteUpdateAsync(u =>
                u.SetProperty(r => r.CodeDigest, digest).SetProperty(r => r.ExpiresAt, expires)
            );
        if (updated != 1)
            throw Problem.Conflict("No pending request for this account. Refresh the list.");
        _context.AddActivity(
            adminId,
            "Reset code issued",
            $"Verified account {dto.UserId} in person."
        );
        await _context.SaveChangesAsync();
        await tx.CommitAsync();
        return new IssuedCodeDto { Code = code, ValidMinutes = Minutes };
    }

    public async Task ResetAsync(ResetPasswordDto dto)
    {
        Rules.Need(
            dto.NewPassword.Length >= 10 && Encoding.UTF8.GetByteCount(dto.NewPassword) <= 72,
            "Use at least 10 characters and no more than 72 UTF-8 bytes."
        );
        string email = dto.Email.Trim().ToLowerInvariant(),
            digest = Digest(dto.Code.Trim().ToUpperInvariant());
        var eligible = _context.PasswordRecoveries.Where(r =>
            r.User.Email == email
            && r.User.IsActive
            && r.User.Role.Name != RoleNames.Admin
            && r.CodeDigest == digest
            && r.ExpiresAt > DateTime.UtcNow
        );
        var user =
            await eligible.Select(r => r.User).AsNoTracking().SingleOrDefaultAsync()
            ?? throw InvalidCode();
        Rules.Need(
            !AuthService.PasswordMatches(user, dto.NewPassword),
            "Choose a new password different from the old one."
        );
        var hash = BCrypt.Net.BCrypt.HashPassword(dto.NewPassword);
        await using var tx = await _context.Database.BeginTransactionAsync();
        if (
            await _context
                .Users.Where(u =>
                    u.Id == user.Id && u.IsActive && u.PasswordHash == user.PasswordHash
                )
                .ExecuteUpdateAsync(s => s.SetProperty(u => u.PasswordHash, hash)) != 1
        )
            throw InvalidCode();
        // A single conditional delete consumes the proof. All three changes commit together.
        if (await eligible.ExecuteDeleteAsync() != 1)
            throw InvalidCode();
        await _context.Sessions.Where(s => s.UserId == user.Id).ExecuteDeleteAsync();
        _context.AddActivity(user.Id, "Password reset", "All previous sessions revoked.");
        await _context.SaveChangesAsync();
        await tx.CommitAsync();
    }

    private static string Digest(string code) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(code)));

    private static Problem InvalidCode() =>
        new(400, "The reset code is invalid, expired or already used.");
}
