using AgriConnect.Contracts.DTOs;
using AgriConnect.Contracts.Enums;
using AgriConnect.Hosting;
using FarmerService.DTOs;
using FarmerService.IServices;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FarmerService.Controllers;

// The authenticated farmer ID comes from the token, not from the form.
[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = RoleNames.Farmer)]
public class SupplyRequestsController : ControllerBase
{
    private readonly ISupplyRequestService _requests;

    public SupplyRequestsController(ISupplyRequestService requests)
    {
        _requests = requests;
    }

    [HttpGet("my-requests")]
    public async Task<ActionResult<List<RequestProgressDto>>> GetMyRequests()
    {
        var result = await _requests.GetFarmerRequestsAsync(User.CurrentUser().Id);
        return Ok(result);
    }

    [HttpPost]
    public async Task<ActionResult<SupplyRequestDto>> Create([FromBody] CreateSupplyRequestDto dto)
    {
        var result = await _requests.CreateRequestAsync(dto, User.CurrentUser());
        return Ok(result);
    }
}
