using System.ComponentModel.DataAnnotations;
using System.Text;
using AdminService.Data;
using AdminService.DTOs;
using AdminService.IServices;
using AdminService.Models;
using AgriConnect.Contracts.DTOs;
using AgriConnect.Contracts.Enums;
using AgriConnect.Hosting;
using Microsoft.EntityFrameworkCore;

namespace AdminService.Services;

public class UserService : IUserService
{
    private readonly AdminDbContext _context;
    private readonly PeerClient _peers;

    public UserService(AdminDbContext context, PeerClient peers)
    {
        _context = context;
        _peers = peers;
    }

    public async Task<UserDto> CreateUserAsync(RegisterRequestDto dto, string role, int? adminId)
    {
        var email = Rules.Text(dto.Email, 150, "Email").ToLowerInvariant();
        Rules.Need(
            new EmailAddressAttribute().IsValid(email) && email.Contains('.'),
            "Enter a valid email address."
        );
        Rules.Need(
            dto.Password.Length >= 10 && Encoding.UTF8.GetByteCount(dto.Password) <= 72,
            "Use a password of at least 10 characters and no more than 72 UTF-8 bytes."
        );
        if (await _context.Users.AnyAsync(u => u.Email == email))
            throw Problem.Conflict("An account already uses this email.");
        var selected =
            await _context.Roles.SingleOrDefaultAsync(r => r.Name == role)
            ?? throw new Problem(400, "Select a valid role.");
        var user = new User
        {
            Username = Rules.Text(dto.Name, 100, "Name"),
            Email = email,
            District = Rules.District(dto.District),
            Phone = Rules.Phone(dto.Phone),
            Role = selected,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.Password),
            ProfilePicture = dto.ProfilePicture,
        };
        _context.Users.Add(user);
        _context.AddActivity(adminId, "Account created", $"{role} · {user.Username}");
        await _context.SaveChangesAsync();
        return ToDto(user);
    }

    public async Task<List<AccountRowDto>> GetAllUsersAsync(string? role = null)
    {
        return await _context
            .Users.AsNoTracking()
            .Where(u => role == null || u.Role.Name == role)
            .OrderBy(u => u.Username)
            .Select(u => new AccountRowDto
            {
                Id = u.Id,
                Name = u.Username,
                Email = u.Email,
                Role = u.Role.Name,
                District = u.District,
                Phone = u.Phone,
                IsActive = u.IsActive,
                ProfilePicture = u.ProfilePicture,
            })
            .ToListAsync();
    }

    public async Task<bool> UpdateStatusAsync(int id, bool active, int adminId)
    {
        if (id == adminId && !active)
            throw Problem.Conflict("You cannot disable your own account.");
        var user = await _context
            .Users.AsNoTracking()
            .Include(u => u.Role)
            .SingleOrDefaultAsync(u => u.Id == id);
        if (user == null)
            return false;
        if (!active && user.Role.Name == RoleNames.Officer)
        {
            var requests = await _peers.GetAsync<List<SupplyRequestDto>>(
                "farmer",
                $"requests?officer={id}"
            );
            var reviews = await _peers.GetAsync<List<VerificationDto>>(
                "officer",
                $"decisions?officer={id}"
            );
            if (requests.Any(r => !reviews.Any(v => v.SupplyRequestId == r.Id)))
                throw Problem.Conflict(
                    "This officer still has assigned requests. Finish those reviews first."
                );
        }
        // Lock the account first, then revoke its sessions and reset code in one local transaction.
        await using var tx = await _context.Database.BeginTransactionAsync();
        await _context
            .Users.Where(u => u.Id == id)
            .ExecuteUpdateAsync(u => u.SetProperty(x => x.IsActive, active));
        if (!active)
        {
            await _context.Sessions.Where(s => s.UserId == id).ExecuteDeleteAsync();
            await _context.PasswordRecoveries.Where(r => r.UserId == id).ExecuteDeleteAsync();
        }
        _context.AddActivity(
            adminId,
            active ? "Account enabled" : "Account disabled",
            user.Username
        );
        await _context.SaveChangesAsync();
        await tx.CommitAsync();
        return true;
    }

    public async Task<int> GetAssignedOfficerAsync(string district)
    {
        var id = await _context
            .Users.Where(u =>
                u.IsActive && u.District == district && u.Role.Name == RoleNames.Officer
            )
            .OrderBy(u => u.Id)
            .Select(u => u.Id)
            .FirstOrDefaultAsync();
        if (id == 0)
            throw Problem.Conflict(
                "There is no active officer in that district. Ask an administrator to add one."
            );
        return id;
    }

    public async Task<UserDto?> GetUserByIdAsync(int id)
    {
        var user = await _context.Users.AsNoTracking()
            .Include(u => u.Role)
            .SingleOrDefaultAsync(u => u.Id == id);
        return user == null ? null : ToDto(user);
    }

    public async Task<UserDto> UpdateUserAsync(int id, UpdateUserDto dto, int adminId)
    {
        var user = await _context.Users.Include(u => u.Role).SingleOrDefaultAsync(u => u.Id == id);
        if (user == null)
            throw Problem.Missing("Account");

        var currentUser = await _context.Users.Include(u => u.Role).SingleOrDefaultAsync(u => u.Id == adminId);
        var isAdmin = currentUser?.Role.Name == RoleNames.Admin;

        var email = Rules.Text(dto.Email, 150, "Email").ToLowerInvariant();
        Rules.Need(
            new EmailAddressAttribute().IsValid(email) && email.Contains('.'),
            "Enter a valid email address."
        );
        if (await _context.Users.AnyAsync(u => u.Email == email && u.Id != id))
            throw Problem.Conflict("Another account already uses this email.");

        user.Username = Rules.Text(dto.Name, 100, "Name");
        user.Email = email;
        user.District = Rules.District(dto.District);
        user.Phone = Rules.Phone(dto.Phone);

        if (isAdmin && !string.IsNullOrWhiteSpace(dto.Role) && dto.Role != user.Role.Name)
        {
            var selectedRole = await _context.Roles.SingleOrDefaultAsync(r => r.Name == dto.Role)
                ?? throw new Problem(400, "Select a valid role.");
            user.Role = selectedRole;
            // Revoke current sessions so the token's role claim is refreshed on next sign-in
            await _context.Sessions.Where(s => s.UserId == id).ExecuteDeleteAsync();
        }

        _context.AddActivity(adminId, "Account updated", $"{user.Role.Name} · {user.Username}");
        await _context.SaveChangesAsync();

        var dtoResult = ToDto(user);
        if (user.Role.Name == RoleNames.Farmer)
        {
            try { await _peers.PutAsync<object>("farmer", $"farmer/{user.Id}", dtoResult); } catch { }
        }
        else if (user.Role.Name == RoleNames.Supplier)
        {
            try { await _peers.PutAsync<object>("supplier", $"supplier/{user.Id}", dtoResult); } catch { }
        }
        else if (user.Role.Name == RoleNames.Officer)
        {
            try { await _peers.PutAsync<object>("officer", $"officer/{user.Id}", dtoResult); } catch { }
        }

        return dtoResult;
    }

    public async Task<bool> UpdateProfilePictureAsync(int userId, string? base64Data)
    {
        var user = await _context.Users.SingleOrDefaultAsync(u => u.Id == userId);
        if (user == null)
            return false;
        user.ProfilePicture = base64Data;
        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<bool> DeleteProfilePictureAsync(int userId)
    {
        var user = await _context.Users.SingleOrDefaultAsync(u => u.Id == userId);
        if (user == null)
            return false;
        user.ProfilePicture = null;
        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<bool> IsUserActiveAsync(int id)
    {
        return await _context.Users.AnyAsync(u => u.Id == id && u.IsActive);
    }

    internal static UserDto ToDto(User user)
    {
        return new UserDto
        {
            Id = user.Id,
            Name = user.Username,
            Email = user.Email,
            Role = user.Role.Name,
            District = user.District,
            Phone = user.Phone,
            ProfilePicture = user.ProfilePicture,
        };
    }
}
