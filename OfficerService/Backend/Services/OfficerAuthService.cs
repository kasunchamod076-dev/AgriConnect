using AgriConnect.Contracts.DTOs;
using AgriConnect.Contracts.Enums;
using AgriConnect.Hosting;
using OfficerService.Data;
using OfficerService.IServices;

namespace OfficerService.Services;

// Delegates auth to AdminService when reachable, falling back to LocalAuthStore when running standalone.
public class OfficerAuthService : IOfficerAuthService
{
    private readonly PeerClient _peers;
    private readonly OfficerDbContext _context;
    private readonly IConfiguration _config;

    public OfficerAuthService(PeerClient peers, OfficerDbContext context, IConfiguration config)
    {
        _peers = peers;
        _context = context;
        _config = config;
    }

    public async Task<LoginResponseDto> LoginAsync(LoginRequestDto dto)
    {
        LoginResponseDto result;
        try
        {
            var login = new RoleLoginDto
            {
                Email = dto.Email,
                Password = dto.Password,
                ExpectedRole = RoleNames.Officer,
            };
            result = await _peers.PostAsync<LoginResponseDto>("admin", "login", login);
        }
        catch (Problem ex) when (ex.Status == 401)
        {
            // Support accounts created in LocalAccounts while AdminService was offline.
            result = await new LocalAuthStore(_context, _config).LoginAsync(dto, RoleNames.Officer);
        }
        catch (HttpRequestException)
        {
            result = await new LocalAuthStore(_context, _config).LoginAsync(dto, RoleNames.Officer);
        }
        catch (TaskCanceledException)
        {
            result = await new LocalAuthStore(_context, _config).LoginAsync(dto, RoleNames.Officer);
        }

        await _context.EnsureProfileAsync(result.User);
        await _context.SaveChangesAsync();
        return result;
    }

    public async Task<UserDto> RegisterAsync(RegisterRequestDto dto)
    {
        if (!string.IsNullOrWhiteSpace(dto.Role) && dto.Role != RoleNames.Officer)
            throw new Problem(400, "Only Agriculture Officer accounts can be created in OfficerService.");
        UserDto user;
        try
        {
            dto.Role = RoleNames.Officer;
            user = await _peers.PostAsync<UserDto>("admin", "register-officer", dto);
        }
        catch (HttpRequestException)
        {
            user = await new LocalAuthStore(_context, _config).RegisterAsync(dto, RoleNames.Officer);
        }
        catch (TaskCanceledException)
        {
            user = await new LocalAuthStore(_context, _config).RegisterAsync(dto, RoleNames.Officer);
        }

        await _context.EnsureProfileAsync(user);
        await _context.SaveChangesAsync();
        return user;
    }

    public async Task<UserDto> GetProfileAsync(int id)
    {
        try
        {
            return await _peers.GetAsync<UserDto>("admin", $"user/{id}");
        }
        catch (Problem ex) when (ex.Status == 404) { }
        catch (HttpRequestException) { }
        catch (TaskCanceledException) { }

        var local = await new LocalAuthStore(_context, _config).GetUserByIdAsync(id);
        if (local != null)
            return local;

        var o = await _context.Officers.FindAsync(id) ?? throw Problem.Missing("Profile");
        return new UserDto
        {
            Id = o.Id,
            Name = o.FullName,
            Email = o.Email,
            Phone = o.Phone,
            District = o.Region,
            Role = RoleNames.Officer,
        };
    }

    public async Task LogoutAsync(int userId, string tokenId)
    {
        try
        {
            await _peers.PostAsync<object>("admin", "logout", new SessionCheckDto { UserId = userId, TokenId = tokenId });
        }
        catch { }

        await new LocalAuthStore(_context, _config).LogoutAsync(tokenId);
    }

    public async Task<UserDto> UpdateProfileAsync(int id, string name, string email, string district, string phone)
    {
        UserDto? updated = null;
        try
        {
            updated = await _peers.PutAsync<UserDto>(
                "admin",
                $"update-user/{id}",
                new { Name = name, Email = email, District = district, Phone = phone, Role = RoleNames.Officer }
            );
        }
        catch (Problem ex) when (ex.Status == 404) { }
        catch (HttpRequestException) { }
        catch (TaskCanceledException) { }

        updated ??= await new LocalAuthStore(_context, _config).UpdateProfileAsync(id, name, email, district, phone)
            ?? throw Problem.Missing("Account");

        await _context.EnsureProfileAsync(updated);
        await _context.SaveChangesAsync();
        return updated;
    }

    public async Task UpdateProfilePictureAsync(int id, string? base64Data)
    {
        try
        {
            await _peers.PutAsync<object>("admin", $"update-user/{id}/picture", new { Data = base64Data });
        }
        catch { }

        await new LocalAuthStore(_context, _config).UpdateProfilePictureAsync(id, base64Data);
    }
}

public class OfficerSessionValidator : ISessionValidator
{
    private readonly PeerClient _peers;
    private readonly OfficerDbContext _db;
    private readonly IConfiguration _config;

    public OfficerSessionValidator(PeerClient peers, OfficerDbContext db, IConfiguration config)
    {
        _peers = peers;
        _db = db;
        _config = config;
    }

    public async Task<bool> IsActiveAsync(int userId, string tokenId)
    {
        try
        {
            if (await _peers.PostAsync<bool>(
                "admin",
                "session",
                new SessionCheckDto { UserId = userId, TokenId = tokenId }
            ))
                return true;
        }
        catch (HttpRequestException) { }
        catch (TaskCanceledException) { }

        return await new LocalAuthStore(_db, _config).IsSessionActiveAsync(userId, tokenId);
    }
}
