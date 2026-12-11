using AgriConnect.Contracts.DTOs;
using AgriConnect.Contracts.Enums;
using AgriConnect.Hosting;
using FarmerService.Data;
using FarmerService.IServices;

namespace FarmerService.Services;

// Delegates auth to AdminService when reachable, falling back to LocalAuthStore when running standalone.
public class FarmerAuthService : IFarmerAuthService
{
    private readonly PeerClient _peers;
    private readonly FarmerDbContext _context;
    private readonly IConfiguration _config;

    public FarmerAuthService(PeerClient peers, FarmerDbContext context, IConfiguration config)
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
                ExpectedRole = RoleNames.Farmer,
            };
            result = await _peers.PostAsync<LoginResponseDto>("admin", "login", login);
        }
        catch (Problem ex) when (ex.Status == 401)
        {
            // Support accounts created in LocalAccounts while AdminService was offline.
            result = await new LocalAuthStore(_context, _config).LoginAsync(dto, RoleNames.Farmer);
        }
        catch (HttpRequestException)
        {
            result = await new LocalAuthStore(_context, _config).LoginAsync(dto, RoleNames.Farmer);
        }
        catch (TaskCanceledException)
        {
            result = await new LocalAuthStore(_context, _config).LoginAsync(dto, RoleNames.Farmer);
        }

        await _context.EnsureProfileAsync(result.User);
        await _context.SaveChangesAsync();
        return result;
    }

    public async Task<UserDto> RegisterAsync(RegisterRequestDto dto)
    {
        if (!string.IsNullOrWhiteSpace(dto.Role) && dto.Role != RoleNames.Farmer)
            throw new Problem(400, "Only Farmer accounts can be created in FarmerService.");
        UserDto user;
        try
        {
            dto.Role = RoleNames.Farmer;
            user = await _peers.PostAsync<UserDto>("admin", "register-farmer", dto);
        }
        catch (HttpRequestException)
        {
            user = await new LocalAuthStore(_context, _config).RegisterAsync(dto, RoleNames.Farmer);
        }
        catch (TaskCanceledException)
        {
            user = await new LocalAuthStore(_context, _config).RegisterAsync(dto, RoleNames.Farmer);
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

        var f = await _context.Farmers.FindAsync(id) ?? throw Problem.Missing("Profile");
        return new UserDto
        {
            Id = f.Id,
            Name = f.FullName,
            Email = f.Email,
            Phone = f.Phone,
            District = f.Location,
            Role = RoleNames.Farmer,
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
                new { Name = name, Email = email, District = district, Phone = phone, Role = RoleNames.Farmer }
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

public class FarmerSessionValidator : ISessionValidator
{
    private readonly PeerClient _peers;
    private readonly FarmerDbContext _db;
    private readonly IConfiguration _config;

    public FarmerSessionValidator(PeerClient peers, FarmerDbContext db, IConfiguration config)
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
