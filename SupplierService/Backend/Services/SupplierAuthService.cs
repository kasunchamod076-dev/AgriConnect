using AgriConnect.Contracts.DTOs;
using AgriConnect.Contracts.Enums;
using AgriConnect.Hosting;
using SupplierService.Data;
using SupplierService.IServices;

namespace SupplierService.Services;

// Delegates auth to AdminService when reachable, falling back to LocalAuthStore when running standalone.
public class SupplierAuthService : ISupplierAuthService
{
    private readonly PeerClient _peers;
    private readonly SupplierDbContext _context;
    private readonly IConfiguration _config;

    public SupplierAuthService(PeerClient peers, SupplierDbContext context, IConfiguration config)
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
                ExpectedRole = RoleNames.Supplier,
            };
            result = await _peers.PostAsync<LoginResponseDto>("admin", "login", login);
        }
        catch (Problem ex) when (ex.Status == 401)
        {
            // Support accounts created in LocalAccounts while AdminService was offline.
            result = await new LocalAuthStore(_context, _config).LoginAsync(dto, RoleNames.Supplier);
        }
        catch (HttpRequestException)
        {
            result = await new LocalAuthStore(_context, _config).LoginAsync(dto, RoleNames.Supplier);
        }
        catch (TaskCanceledException)
        {
            result = await new LocalAuthStore(_context, _config).LoginAsync(dto, RoleNames.Supplier);
        }

        await _context.EnsureProfileAsync(result.User);
        await _context.SaveChangesAsync();
        return result;
    }

    public async Task<UserDto> RegisterAsync(RegisterRequestDto dto)
    {
        if (!string.IsNullOrWhiteSpace(dto.Role) && dto.Role != RoleNames.Supplier)
            throw new Problem(400, "Only Supplier accounts can be created in SupplierService.");
        UserDto user;
        try
        {
            dto.Role = RoleNames.Supplier;
            user = await _peers.PostAsync<UserDto>("admin", "register-supplier", dto);
        }
        catch (HttpRequestException)
        {
            user = await new LocalAuthStore(_context, _config).RegisterAsync(dto, RoleNames.Supplier);
        }
        catch (TaskCanceledException)
        {
            user = await new LocalAuthStore(_context, _config).RegisterAsync(dto, RoleNames.Supplier);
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

        var s = await _context.Suppliers.FindAsync(id) ?? throw Problem.Missing("Profile");
        return new UserDto
        {
            Id = s.Id,
            Name = s.CompanyName,
            Email = s.Email,
            Phone = s.Phone,
            District = s.Address,
            Role = RoleNames.Supplier,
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
                new { Name = name, Email = email, District = district, Phone = phone, Role = RoleNames.Supplier }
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

public class SupplierSessionValidator : ISessionValidator
{
    private readonly PeerClient _peers;
    private readonly SupplierDbContext _db;
    private readonly IConfiguration _config;

    public SupplierSessionValidator(PeerClient peers, SupplierDbContext db, IConfiguration config)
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
