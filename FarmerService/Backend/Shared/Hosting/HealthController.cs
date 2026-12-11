using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AgriConnect.Hosting;

[ApiController, AllowAnonymous]
public class HealthController : ControllerBase
{
    // The launcher waits until each service has finished its own database setup.
    [HttpGet("/health")]
    public IActionResult Get() => Ok(new { status = "ready" });
}
