using System.ComponentModel.DataAnnotations;
using System.Data;
using System.Data.Common;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using AgriConnect.Contracts.DTOs;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

namespace AgriConnect.Hosting;

// Standalone credential and session store used when AdminService is offline.
public sealed class LocalAuthStore
{
    private readonly DbContext _db;
    private readonly IConfiguration _config;

    public LocalAuthStore(DbContext db, IConfiguration config)
    {
        _db = db;
        _config = config;
    }

    public static async Task EnsureTablesAsync(DbContext db)
    {
        if (db.Database.IsSqlite())
        {
            await db.Database.ExecuteSqlRawAsync(
                """
                CREATE TABLE IF NOT EXISTS "LocalAccounts" (
                    "Id" INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
                    "Name" TEXT NOT NULL,
                    "Email" TEXT NOT NULL UNIQUE,
                    "PasswordHash" TEXT NOT NULL,
                    "Role" TEXT NOT NULL,
                    "District" TEXT NOT NULL,
                    "Phone" TEXT NOT NULL,
                    "ProfilePicture" TEXT NULL,
                    "IsActive" INTEGER NOT NULL DEFAULT 1,
                    "CreatedAt" TEXT NOT NULL
                );
                CREATE TABLE IF NOT EXISTS "LocalSessions" (
                    "Digest" TEXT NOT NULL PRIMARY KEY,
                    "UserId" INTEGER NOT NULL,
                    "ExpiresAt" TEXT NOT NULL
                );
                """
            );
        }
        else
        {
            await db.Database.ExecuteSqlRawAsync(
                """
                IF OBJECT_ID(N'dbo.LocalAccounts', N'U') IS NULL
                CREATE TABLE dbo.LocalAccounts (
                    Id INT IDENTITY(10000,1) NOT NULL PRIMARY KEY,
                    Name NVARCHAR(100) NOT NULL,
                    Email NVARCHAR(150) NOT NULL UNIQUE,
                    PasswordHash NVARCHAR(200) NOT NULL,
                    Role NVARCHAR(50) NOT NULL,
                    District NVARCHAR(80) NOT NULL,
                    Phone NVARCHAR(20) NOT NULL,
                    ProfilePicture NVARCHAR(MAX) NULL,
                    IsActive BIT NOT NULL DEFAULT 1,
                    CreatedAt DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME()
                );
                IF OBJECT_ID(N'dbo.LocalSessions', N'U') IS NULL
                CREATE TABLE dbo.LocalSessions (
                    Digest NVARCHAR(64) NOT NULL PRIMARY KEY,
                    UserId INT NOT NULL,
                    ExpiresAt DATETIME2 NOT NULL
                );
                """
            );
        }
    }

    public async Task<UserDto> RegisterAsync(RegisterRequestDto dto, string role)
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
        var name = Rules.Text(dto.Name, 100, "Name");
        var district = Rules.District(dto.District);
        var phone = Rules.Phone(dto.Phone);
        var hash = BCrypt.Net.BCrypt.HashPassword(dto.Password);

        await EnsureTablesAsync(_db);
        var conn = await OpenAsync();

        await using (var check = conn.CreateCommand())
        {
            check.CommandText = "SELECT COUNT(1) FROM LocalAccounts WHERE Email = @email";
            AddParam(check, "@email", email);
            var exists = Convert.ToInt32(await check.ExecuteScalarAsync()) > 0;
            if (exists)
                throw Problem.Conflict("An account already uses this email.");
        }

        int newId;
        await using (var insert = conn.CreateCommand())
        {
            insert.CommandText = _db.Database.IsSqlite()
                ? """
                  INSERT INTO LocalAccounts (Name, Email, PasswordHash, Role, District, Phone, ProfilePicture, IsActive, CreatedAt)
                  VALUES (@name, @email, @hash, @role, @district, @phone, @pic, 1, @now);
                  SELECT last_insert_rowid();
                  """
                : """
                  INSERT INTO LocalAccounts (Name, Email, PasswordHash, Role, District, Phone, ProfilePicture, IsActive, CreatedAt)
                  OUTPUT INSERTED.Id
                  VALUES (@name, @email, @hash, @role, @district, @phone, @pic, 1, @now);
                  """;
            AddParam(insert, "@name", name);
            AddParam(insert, "@email", email);
            AddParam(insert, "@hash", hash);
            AddParam(insert, "@role", role);
            AddParam(insert, "@district", district);
            AddParam(insert, "@phone", phone);
            AddParam(insert, "@pic", (object?)dto.ProfilePicture ?? DBNull.Value);
            AddParam(insert, "@now", DateTime.UtcNow);
            newId = Convert.ToInt32(await insert.ExecuteScalarAsync());
        }

        return new UserDto
        {
            Id = newId,
            Name = name,
            Email = email,
            Role = role,
            District = district,
            Phone = phone,
            ProfilePicture = dto.ProfilePicture,
        };
    }

    public async Task<LoginResponseDto> LoginAsync(LoginRequestDto dto, string expectedRole)
    {
        var email = dto.Email.Trim().ToLowerInvariant();
        await EnsureTablesAsync(_db);
        var conn = await OpenAsync();

        UserDto? user = null;
        string? hash = null;
        bool active = false;

        await using (var cmd = conn.CreateCommand())
        {
            cmd.CommandText = """
                SELECT Id, Name, Email, PasswordHash, Role, District, Phone, ProfilePicture, IsActive
                FROM LocalAccounts
                WHERE Email = @email
                """;
            AddParam(cmd, "@email", email);
            await using var reader = await cmd.ExecuteReaderAsync();
            if (await reader.ReadAsync())
            {
                user = new UserDto
                {
                    Id = reader.GetInt32(0),
                    Name = reader.GetString(1),
                    Email = reader.GetString(2),
                    Role = reader.GetString(4),
                    District = reader.GetString(5),
                    Phone = reader.GetString(6),
                    ProfilePicture = reader.IsDBNull(7) ? null : reader.GetString(7),
                };
                hash = reader.GetString(3);
                active = Convert.ToBoolean(reader.GetValue(8));
            }
        }

        if (
            user == null
            || !active
            || user.Role != expectedRole
            || hash == null
            || dto.Password.Length is < 1 or > 100
            || Encoding.UTF8.GetByteCount(dto.Password) > 72
            || !BCrypt.Net.BCrypt.Verify(dto.Password, hash)
        )
            throw new Problem(401, "Email or password is incorrect, or this account is inactive.");

        var tokenId = Guid.NewGuid().ToString("N");
        var minutes = _config.GetValue<int>("JwtSettings:ExpiryMinutes");
        if (minutes <= 0)
            minutes = 120;
        var expiry = DateTime.UtcNow.AddMinutes(minutes);

        await using (var del = conn.CreateCommand())
        {
            del.CommandText = "DELETE FROM LocalSessions WHERE ExpiresAt <= @now";
            AddParam(del, "@now", DateTime.UtcNow);
            await del.ExecuteNonQueryAsync();
        }

        await using (var ins = conn.CreateCommand())
        {
            ins.CommandText = """
                INSERT INTO LocalSessions (Digest, UserId, ExpiresAt)
                VALUES (@digest, @uid, @exp)
                """;
            AddParam(ins, "@digest", Digest(tokenId));
            AddParam(ins, "@uid", user.Id);
            AddParam(ins, "@exp", expiry);
            await ins.ExecuteNonQueryAsync();
        }

        return new LoginResponseDto
        {
            Token = GenerateJwtToken(user, tokenId, expiry),
            ExpiresIn = minutes * 60,
            User = user,
        };
    }

    public async Task<bool> IsSessionActiveAsync(int userId, string tokenId)
    {
        await EnsureTablesAsync(_db);
        var conn = await OpenAsync();
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            SELECT COUNT(1)
            FROM LocalSessions s
            INNER JOIN LocalAccounts a ON a.Id = s.UserId
            WHERE s.Digest = @digest AND s.UserId = @uid AND s.ExpiresAt > @now AND a.IsActive = 1
            """;
        AddParam(cmd, "@digest", Digest(tokenId));
        AddParam(cmd, "@uid", userId);
        AddParam(cmd, "@now", DateTime.UtcNow);
        return Convert.ToInt32(await cmd.ExecuteScalarAsync()) > 0;
    }

    public async Task LogoutAsync(string tokenId)
    {
        await EnsureTablesAsync(_db);
        var conn = await OpenAsync();
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = "DELETE FROM LocalSessions WHERE Digest = @digest";
        AddParam(cmd, "@digest", Digest(tokenId));
        await cmd.ExecuteNonQueryAsync();
    }

    public async Task<UserDto?> GetUserByIdAsync(int userId)
    {
        await EnsureTablesAsync(_db);
        var conn = await OpenAsync();
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            SELECT Id, Name, Email, Role, District, Phone, ProfilePicture
            FROM LocalAccounts
            WHERE Id = @id
            """;
        AddParam(cmd, "@id", userId);
        await using var reader = await cmd.ExecuteReaderAsync();
        if (!await reader.ReadAsync())
            return null;
        return new UserDto
        {
            Id = reader.GetInt32(0),
            Name = reader.GetString(1),
            Email = reader.GetString(2),
            Role = reader.GetString(3),
            District = reader.GetString(4),
            Phone = reader.GetString(5),
            ProfilePicture = reader.IsDBNull(6) ? null : reader.GetString(6),
        };
    }

    public async Task<UserDto?> UpdateProfileAsync(int userId, string name, string email, string district, string phone)
    {
        var cleanEmail = Rules.Text(email, 150, "Email").ToLowerInvariant();
        Rules.Need(
            new EmailAddressAttribute().IsValid(cleanEmail) && cleanEmail.Contains('.'),
            "Enter a valid email address."
        );
        var cleanName = Rules.Text(name, 100, "Name");
        var cleanDistrict = Rules.District(district);
        var cleanPhone = Rules.Phone(phone);

        await EnsureTablesAsync(_db);
        var conn = await OpenAsync();
        await using (var check = conn.CreateCommand())
        {
            check.CommandText = "SELECT COUNT(1) FROM LocalAccounts WHERE Email = @email AND Id <> @id";
            AddParam(check, "@email", cleanEmail);
            AddParam(check, "@id", userId);
            if (Convert.ToInt32(await check.ExecuteScalarAsync()) > 0)
                throw Problem.Conflict("Another account already uses this email.");
        }

        await using (var upd = conn.CreateCommand())
        {
            upd.CommandText = """
                UPDATE LocalAccounts
                SET Name = @name, Email = @email, District = @district, Phone = @phone
                WHERE Id = @id
                """;
            AddParam(upd, "@name", cleanName);
            AddParam(upd, "@email", cleanEmail);
            AddParam(upd, "@district", cleanDistrict);
            AddParam(upd, "@phone", cleanPhone);
            AddParam(upd, "@id", userId);
            if (await upd.ExecuteNonQueryAsync() == 0)
                return null;
        }

        var updated = await GetUserByIdAsync(userId);
        if (updated == null)
            return null;

        var tokenId = Guid.NewGuid().ToString("N");
        var minutes = _config.GetValue<int>("JwtSettings:ExpiryMinutes");
        if (minutes <= 0)
            minutes = 120;
        var expiry = DateTime.UtcNow.AddMinutes(minutes);
        await using (var ins = conn.CreateCommand())
        {
            ins.CommandText = "INSERT INTO LocalSessions (Digest, UserId, ExpiresAt) VALUES (@digest, @uid, @exp)";
            AddParam(ins, "@digest", Digest(tokenId));
            AddParam(ins, "@uid", userId);
            AddParam(ins, "@exp", expiry);
            await ins.ExecuteNonQueryAsync();
        }
        updated.Token = GenerateJwtToken(updated, tokenId, expiry);
        return updated;
    }

    public async Task<bool> UpdateProfilePictureAsync(int userId, string? base64Data)
    {
        await EnsureTablesAsync(_db);
        var conn = await OpenAsync();
        await using var upd = conn.CreateCommand();
        upd.CommandText = "UPDATE LocalAccounts SET ProfilePicture = @pic WHERE Id = @id";
        AddParam(upd, "@pic", (object?)base64Data ?? DBNull.Value);
        AddParam(upd, "@id", userId);
        return await upd.ExecuteNonQueryAsync() > 0;
    }

    private async Task<DbConnection> OpenAsync()
    {
        var conn = _db.Database.GetDbConnection();
        if (conn.State != ConnectionState.Open)
            await conn.OpenAsync();
        return conn;
    }

    private static void AddParam(DbCommand cmd, string name, object value)
    {
        var p = cmd.CreateParameter();
        p.ParameterName = name;
        p.Value = value;
        cmd.Parameters.Add(p);
    }

    private static string Digest(string id) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(id)));

    private string GenerateJwtToken(UserDto user, string tokenId, DateTime expires)
    {
        var settings = _config.GetSection("JwtSettings");
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(settings["SecretKey"]!));
        var claims = new List<Claim>
        {
            new Claim(JwtRegisteredClaimNames.Jti, tokenId),
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim(ClaimTypes.Name, user.Name),
            new Claim(ClaimTypes.Email, user.Email),
            new Claim(ClaimTypes.Role, user.Role),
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
