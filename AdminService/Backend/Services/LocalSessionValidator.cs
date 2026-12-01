using AdminService.IServices;
using AgriConnect.Hosting;

namespace AdminService.Services;

// Admin can check its own sessions locally; the other services ask it over HTTP.
public class LocalSessionValidator : ISessionValidator
{
    private readonly IAuthService _auth;

    public LocalSessionValidator(IAuthService auth)
    {
        _auth = auth;
    }

    public Task<bool> IsActiveAsync(int userId, string tokenId)
    {
        return _auth.IsSessionActiveAsync(userId, tokenId);
    }
}
