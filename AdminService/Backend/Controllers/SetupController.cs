using AdminService.DTOs;
using AgriConnect.Hosting;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AdminService.Controllers;

// Give forms the supported districts and units.
[ApiController]
[Route("api/[controller]")]
public class SetupController : ControllerBase
{
    [AllowAnonymous]
    [HttpGet]
    public ActionResult<SetupDto> GetSetup()
    {
        return Ok(
            new SetupDto
            {
                Districts = Rules.Districts,
                Units = Rules.Units,
            }
        );
    }
}
