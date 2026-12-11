using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using AgriConnect.Contracts.DTOs;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.IdentityModel.Tokens;

namespace AgriConnect.Hosting;

public interface ISessionValidator
{
    Task<bool> IsActiveAsync(int userId, string tokenId);
}

public class RemoteSessionValidator : ISessionValidator
{
    private readonly PeerClient _client;

    public RemoteSessionValidator(PeerClient client)
    {
        _client = client;
    }

    public Task<bool> IsActiveAsync(int userId, string tokenId)
    {
        var check = new SessionCheckDto { UserId = userId, TokenId = tokenId };
        return _client.PostAsync<bool>("admin", "session", check);
    }
}

public static class Identity
{
    // Read the owner from the verified token, never from a form field.
    public static UserDto CurrentUser(this ClaimsPrincipal user)
    {
        return new UserDto
        {
            Id = int.Parse(user.FindFirstValue(ClaimTypes.NameIdentifier)!),
            Name = user.FindFirstValue(ClaimTypes.Name)!,
            Email = user.FindFirstValue(ClaimTypes.Email)!,
            Role = user.FindFirstValue(ClaimTypes.Role)!,
            District = user.FindFirstValue("district")!,
            Phone = user.FindFirstValue("phone")!,
        };
    }

    public static void AddAgriAuthentication(
        this IServiceCollection services,
        IConfiguration config
    )
    {
        var key = config["JwtSettings:SecretKey"];
        if (key == null || key.Length < 32 || (config["PeerKey"]?.Length ?? 0) < 32)
            throw new InvalidOperationException(
                "Start with the launcher. It sets separate random JWT and peer keys for all services."
            );

        services
            .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.MapInboundClaims = false;
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)),
                    ValidateIssuer = true,
                    ValidIssuer = config["JwtSettings:Issuer"],
                    ValidateAudience = true,
                    ValidAudience = config["JwtSettings:Audience"],
                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.Zero,
                    ValidAlgorithms = new[] { SecurityAlgorithms.HmacSha256 },
                    NameClaimType = ClaimTypes.Name,
                    RoleClaimType = ClaimTypes.Role,
                };
                options.Events = new JwtBearerEvents
                {
                    OnMessageReceived = context =>
                    {
                        // Buyers do not need a session; forwarded calls are checked by the destination API.
                        if (
                            context
                                .HttpContext.GetEndpoint()
                                ?.Metadata.GetMetadata<IAllowAnonymous>() != null
                            || context.Request.Path.StartsWithSegments("/internal")
                        )
                            context.NoResult();
                        return Task.CompletedTask;
                    },
                    OnTokenValidated = async context =>
                    {
                        var user = context.Principal!;
                        var validator =
                            context.HttpContext.RequestServices.GetRequiredService<ISessionValidator>();
                        string? tokenId = user.FindFirstValue(JwtRegisteredClaimNames.Jti);
                        if (
                            !int.TryParse(
                                user.FindFirstValue(ClaimTypes.NameIdentifier),
                                out int id
                            )
                            || string.IsNullOrEmpty(tokenId)
                            || !await validator.IsActiveAsync(id, tokenId)
                        )
                            context.Fail("This account or session is no longer active.");
                    },
                    OnChallenge = async context =>
                    {
                        context.HandleResponse();
                        context.Response.StatusCode = 401;
                        await context.Response.WriteAsJsonAsync(
                            new ErrorResponseDto
                            {
                                Message =
                                    "Sign in again. The session expired or the account is inactive.",
                            }
                        );
                    },
                    OnForbidden = context =>
                        context.Response.WriteAsJsonAsync(
                            new ErrorResponseDto
                            {
                                Message = "This action is not available for your role.",
                            }
                        ),
                };
            });
        services.AddAuthorization();
    }
}

// Only another running service may call /internal. This key is never sent to the browser.
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public sealed class ServiceOnlyAttribute : Attribute, IAuthorizationFilter
{
    public void OnAuthorization(AuthorizationFilterContext context)
    {
        var http = context.HttpContext;
        var key = http.RequestServices.GetRequiredService<IConfiguration>()["PeerKey"]!;
        if (!Rules.EqualSecret(http.Request.Headers["X-Agri-Peer"].ToString(), key))
            context.Result = new ObjectResult(
                new ErrorResponseDto { Message = "Service authentication required." }
            )
            {
                StatusCode = 403,
            };
    }
}
