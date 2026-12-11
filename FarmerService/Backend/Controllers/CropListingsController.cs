using AgriConnect.Contracts.DTOs;
using AgriConnect.Contracts.Enums;
using AgriConnect.Hosting;
using FarmerService.DTOs;
using FarmerService.IServices;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FarmerService.Controllers;

// Visitors can browse harvests. Only the owner can publish or close a listing.
[ApiController]
[Route("api/[controller]")]
[Authorize]
public class CropListingsController : ControllerBase
{
    private readonly ICropListingService _crops;

    public CropListingsController(ICropListingService crops)
    {
        _crops = crops;
    }

    [AllowAnonymous]
    [HttpGet]
    public async Task<ActionResult<List<CropListingDto>>> GetAvailable()
    {
        var result = await _crops.GetListingsAsync();
        return Ok(result);
    }

    // Allows Administrators and Agriculture Officers to view both Available and Closed harvests.
    [HttpGet("all")]
    [Authorize(Roles = $"{RoleNames.Admin},{RoleNames.Officer}")]
    public async Task<ActionResult<List<CropListingDto>>> GetAllForStaff()
    {
        var result = await _crops.GetListingsAsync(includeUnavailable: true);
        return Ok(result);
    }

    [HttpGet("my-listings")]
    [Authorize(Roles = RoleNames.Farmer)]
    public async Task<ActionResult<List<CropListingDto>>> GetMyListings()
    {
        var result = await _crops.GetListingsAsync(User.CurrentUser().Id);
        return Ok(result);
    }

    [HttpPost]
    [Authorize(Roles = RoleNames.Farmer)]
    public async Task<ActionResult<IdResponseDto>> Create([FromBody] CreateCropListingDto dto)
    {
        var result = await _crops.CreateListingAsync(dto, User.CurrentUser());
        return Ok(result);
    }

    [HttpPatch("{id:int}/close")]
    [Authorize(Roles = $"{RoleNames.Farmer},{RoleNames.Admin},{RoleNames.Officer}")]
    public async Task<IActionResult> Close(int id)
    {
        var updated = await _crops.CloseListingAsync(id, User.CurrentUser());
        if (!updated)
            return NotFound(new { message = "Harvest listing not found." });
        return NoContent();
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = $"{RoleNames.Farmer},{RoleNames.Admin},{RoleNames.Officer}")]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateCropListingDto dto)
    {
        var updated = await _crops.UpdateListingAsync(id, dto, User.CurrentUser());
        if (!updated)
            return NotFound(new { message = "Harvest listing not found." });
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = $"{RoleNames.Farmer},{RoleNames.Admin},{RoleNames.Officer}")]
    public async Task<IActionResult> Delete(int id)
    {
        var deleted = await _crops.DeleteListingAsync(id, User.CurrentUser());
        if (!deleted)
            return NotFound(new { message = "Harvest listing not found." });
        return NoContent();
    }

    [HttpPatch("{id:int}/image")]
    [HttpPost("{id:int}/image")]
    [HttpPut("{id:int}/image")]
    [Authorize(Roles = $"{RoleNames.Farmer},{RoleNames.Admin},{RoleNames.Officer}")]
    public async Task<IActionResult> UpdateImage(int id, [FromBody] CropImageDto dto)
    {
        var updated = await _crops.UpdateImageAsync(id, User.CurrentUser(), dto.Data);
        if (!updated)
            return NotFound(new { message = "Harvest listing not found." });
        return NoContent();
    }

    [HttpDelete("{id:int}/image")]
    [Authorize(Roles = $"{RoleNames.Farmer},{RoleNames.Admin},{RoleNames.Officer}")]
    public async Task<IActionResult> DeleteImage(int id)
    {
        var updated = await _crops.DeleteImageAsync(id, User.CurrentUser());
        if (!updated)
            return NotFound(new { message = "Harvest listing not found." });
        return NoContent();
    }
}
