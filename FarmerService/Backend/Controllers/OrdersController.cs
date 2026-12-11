using AgriConnect.Contracts.Enums;
using AgriConnect.Hosting;
using FarmerService.DTOs;
using FarmerService.IServices;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FarmerService.Controllers;

// Confirm a stored quotation; the browser cannot supply an order total.
[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = RoleNames.Farmer)]
public class OrdersController : ControllerBase
{
    private readonly IOrderService _orders;

    public OrdersController(IOrderService orders)
    {
        _orders = orders;
    }

    [HttpGet]
    public async Task<ActionResult<List<OrderDto>>> GetMyOrders()
    {
        var result = await _orders.GetFarmerOrdersAsync(User.CurrentUser().Id);
        return Ok(result);
    }

    [HttpPost("confirm")]
    [HttpPost]
    public async Task<ActionResult<OrderDto>> Confirm([FromBody] ConfirmOrderDto dto)
    {
        var result = await _orders.ConfirmOrderAsync(dto, User.CurrentUser().Id);
        return Ok(result);
    }
}
