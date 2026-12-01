using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using AdminService.Data;
using AdminService.IServices;
using AdminService.Models;
using AgriConnect.Contracts.DTOs;
using AgriConnect.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

namespace AdminService.Services;

public class AuthService : IAuthService
{
    private readonly AdminDbContext _context;
    private readonly IConfiguration _config;

    public AuthService(AdminDbContext context, IConfiguration config)
    {
        _context = context;
        _config = config;
    }

    public async Task<LoginResponseDto> LoginAsync(LoginRequestDto dto, string? expectedRole = null)
    {
        var email = dto.Email.Trim().ToLowerInvariant();
        var user = await _context
            .Users.Include(u => u.Role)
            .SingleOrDefaultAsync(u => u.Email == email);
        if (
            user == null
            || !user.IsActive
            || (expectedRole != null && user.Role.Name != expectedRole)
            || !PasswordMatches(user, dto.Password)
        )
            throw new Problem(401, "Email or password is incorrect, or this account is inactive.");
        // Check the same credential again under a short lock before saving a session. A concurrent
        // reset/disable either revokes this new session or finishes before this check and blocks it.
        await _context.Sessions.Where(s => s.ExpiresAt <= DateTime.UtcNow).ExecuteDeleteAsync();
        await using var tx = await _context.Database.BeginTransactionAsync(
            System.Data.IsolationLevel.Serializable
        );
        if (
            !await _context.Users.AnyAsync(u =>
                u.Id == user.Id && u.IsActive && u.PasswordHash == user.PasswordHash
            )
        )
            throw new Problem(401, "Account details changed. Sign in again.");
        var tokenId = Guid.NewGuid().ToString("N");
        var minutes = _config.GetValue<int>("JwtSettings:ExpiryMinutes");
        var expiry = DateTime.UtcNow.AddMinutes(minutes);
        // A session row lets logout or an administrator revoke an otherwise valid JWT.
        _context.Sessions.Add(
            new Session
            {
                Digest = Digest(tokenId),
                UserId = user.Id,
                ExpiresAt = expiry,
            }
        );
        _context.AddActivity(user.Id, "Signed in", user.Username);
        await _context.SaveChangesAsync();
        await tx.CommitAsync();
        return new LoginResponseDto
        {
            Token = GenerateJwtToken(user, tokenId, expiry),
            ExpiresIn = minutes * 60,
            User = UserService.ToDto(user),
        };
    }

    public async Task LogoutAsync(string tokenId)
    {
        var digest = Digest(tokenId);
        await _context.Sessions.Where(s => s.Digest == digest).ExecuteDeleteAsync();
    }

    public async Task<bool> IsSessionActiveAsync(int userId, string tokenId)
    {
        var digest = Digest(tokenId);
        return await _context.Sessions.AnyAsync(s =>
            s.Digest == digest
            && s.UserId == userId
            && s.ExpiresAt > DateTime.UtcNow
            && s.User.IsActive
        );
    }

    internal static bool PasswordMatches(User user, string password)
    {
        if (password.Length is < 1 or > 100)
            return false;
        if (user.PasswordHash.StartsWith("$2", StringComparison.Ordinal))
            return Encoding.UTF8.GetByteCount(password) <= 72
                && BCrypt.Net.BCrypt.Verify(password, user.PasswordHash);
        // The previous corrected ZIP used ASP.NET Identity hashes. Keep those accounts usable.
        return new PasswordHasher<User>().VerifyHashedPassword(user, user.PasswordHash, password)
            != PasswordVerificationResult.Failed;
    }

    public async Task<string> RefreshTokenAsync(int userId)
    {
        var user = await _context.Users.Include(u => u.Role).SingleOrDefaultAsync(u => u.Id == userId)
            ?? throw Problem.Missing("Account");
        var session = await _context.Sessions
            .Where(s => s.UserId == userId && s.ExpiresAt > DateTime.UtcNow)
            .FirstOrDefaultAsync();

        string tokenId = Guid.NewGuid().ToString("N");
        var expires = DateTime.UtcNow.AddHours(8);
        if (session != null)
        {
            _context.Sessions.Remove(session);
        }
        _context.Sessions.Add(new Session
        {
            Digest = Digest(tokenId),
            UserId = userId,
            ExpiresAt = expires,
        });
        await _context.SaveChangesAsync();
        return GenerateJwtToken(user, tokenId, expires);
    }

    private static string Digest(string id) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(id)));

    private string GenerateJwtToken(User user, string tokenId, DateTime expires)
    {
        var settings = _config.GetSection("JwtSettings");
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(settings["SecretKey"]!));
        var claims = new List<Claim>
        {
            new Claim(JwtRegisteredClaimNames.Jti, tokenId),
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim(ClaimTypes.Name, user.Username),
            new Claim(ClaimTypes.Email, user.Email),
            new Claim(ClaimTypes.Role, user.Role.Name),
            new Claim("district", user.District),
            new Claim("phone", user.Phone),
        };
        var jwt = new JwtSecurityToken(
            settings["Issuer"],
            settings["Audience"],
            claims,
            expires: expires,
            signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256)
        );
        return new JwtSecurityTokenHandler().WriteToken(jwt);
    }
}
