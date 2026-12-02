using AgriConnect.Contracts.DTOs;
using AgriConnect.Contracts.Enums;
using AgriConnect.Hosting;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SupplierService.DTOs;
using SupplierService.IServices;

namespace SupplierService.Controllers;

// A supplier can change only their own stock lines.
[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = RoleNames.Supplier)]
public class InventoryController : ControllerBase
{
    private readonly IInventoryService _inventory;

    public InventoryController(IInventoryService inventory)
    {
        _inventory = inventory;
    }

    [HttpGet("my-items")]
    public async Task<ActionResult<List<InventoryDto>>> GetMyItems()
    {
        var result = await _inventory.GetSupplierItemsAsync(User.CurrentUser().Id);
        return Ok(result);
    }

    [HttpPost]
    public async Task<ActionResult<IdResponseDto>> Create([FromBody] CreateInventoryDto dto)
    {
        var result = await _inventory.CreateItemAsync(dto, User.CurrentUser());
        return Ok(result);
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateInventoryDto dto)
    {
        var updated = await _inventory.UpdateItemAsync(id, dto, User.CurrentUser().Id);
        if (!updated)
            return NotFound(new { message = "Your inventory item not found." });
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var deleted = await _inventory.DeleteItemAsync(id, User.CurrentUser().Id);
        if (!deleted)
            return NotFound(new { message = "Your inventory item not found." });
        return NoContent();
    }
}
