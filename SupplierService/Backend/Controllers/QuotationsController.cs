using AgriConnect.Contracts.DTOs;
using AgriConnect.Contracts.Enums;
using AgriConnect.Hosting;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SupplierService.DTOs;
using SupplierService.IServices;

namespace SupplierService.Controllers;

// The service checks regional eligibility and calculates the quotation total.
[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = RoleNames.Supplier)]
public class QuotationsController : ControllerBase
{
    private readonly IQuotationService _quotations;

    public QuotationsController(IQuotationService quotations)
    {
        _quotations = quotations;
    }

    [HttpGet("my-quotations")]
    public async Task<ActionResult<List<QuotationDto>>> GetMyQuotations()
    {
        var result = await _quotations.GetQuotationsAsync(supplier: User.CurrentUser().Id);
        return Ok(result);
    }

    [HttpPost]
    public async Task<ActionResult<QuotationDto>> Create([FromBody] CreateQuotationDto dto)
    {
        var result = await _quotations.CreateQuotationAsync(dto, User.CurrentUser());
        return Ok(result);
    }
}
