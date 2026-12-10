using AgriConnect.Contracts.DTOs;
using AgriConnect.Hosting;
using Microsoft.EntityFrameworkCore;
using SupplierService.Data;
using SupplierService.DTOs;
using SupplierService.IServices;
using SupplierService.Models;

namespace SupplierService.Services;

public class QuotationService : IQuotationService
{
    private readonly SupplierDbContext _context;
    private readonly PeerClient _peers;

    public QuotationService(SupplierDbContext context, PeerClient peers)
    {
        _context = context;
        _peers = peers;
    }

    public async Task<List<QuotationDto>> GetQuotationsAsync(
        int? request = null,
        int? farmer = null,
        string? district = null,
        int? supplier = null
    )
    {
        return await _context
            .Quotations.AsNoTracking()
            .Where(q =>
                (request == null || q.SupplyRequestId == request)
                && (farmer == null || q.FarmerId == farmer)
                && (district == null || q.District == district)
                && (supplier == null || q.SupplierId == supplier)
            )
            .OrderBy(q => q.Id)
            .Select(q => new QuotationDto
            {
                Id = q.Id,
                SupplyRequestId = q.SupplyRequestId,
                SupplierId = q.SupplierId,
                SupplierName = q.Supplier.CompanyName,
                ItemName = q.ItemName,
                Quantity = q.Quantity,
                UnitPrice = q.UnitPrice,
                TotalPrice = q.TotalPrice,
                AvailableStock = q.AvailableStock,
                EstimatedDelivery = q.EstimatedDelivery,
                District = q.District,
                CreatedAt = q.CreatedAt,
            })
            .ToListAsync();
    }

    public async Task<QuotationDto> CreateQuotationAsync(CreateQuotationDto dto, UserDto supplier)
    {
        var request = (
            await _peers.GetAsync<List<SupplyRequestDto>>("farmer", $"requests?id={dto.RequestId}")
        ).SingleOrDefault();
        if (request == null || request.District != supplier.District)
            throw Problem.Missing("Regional request");
        var decisions = await _peers.GetAsync<List<VerificationDto>>(
            "officer",
            $"decisions?request={request.Id}"
        );
        if (request.Status is "OrderConfirmed" or "Confirmed" or "Completed" || decisions.Count > 0)
            throw Problem.Conflict("The officer has closed quotation collection.");
        var item =
            await _context.InventoryItems.SingleOrDefaultAsync(i =>
                i.Id == dto.InventoryId && i.SupplierId == supplier.Id
            ) ?? throw Problem.Missing("Your stock item");
        Rules.Need(
            string.Equals(item.ProductName, request.ItemName, StringComparison.OrdinalIgnoreCase)
                && item.Unit == request.Unit,
            "Choose stock matching the requested item and unit."
        );
        if (item.Quantity < request.Quantity)
            throw Problem.Conflict("Not enough stock to cover the full request.");
        if (
            await _context.Quotations.AnyAsync(q =>
                q.SupplyRequestId == request.Id && q.SupplierId == supplier.Id
            )
        )
            throw Problem.Conflict("You have already quoted for this request.");
        Rules.Price(dto.UnitPrice);
        Rules.Need(
            dto.EstimatedDelivery.Date >= Rules.Today,
            "Delivery estimate cannot be in the past."
        );
        // Derive the quantity and available stock from their owners, not from browser input.
        var quotation = new Quotation
        {
            SupplierId = supplier.Id,
            SupplyRequestId = request.Id,
            FarmerId = request.FarmerId,
            ItemName = request.ItemName,
            Quantity = request.Quantity,
            UnitPrice = dto.UnitPrice,
            TotalPrice = dto.UnitPrice * request.Quantity,
            InventoryItemId = item.Id,
            AvailableStock = item.Quantity,
            EstimatedDelivery = dto.EstimatedDelivery.Date,
            District = request.District,
        };
        _context.Quotations.Add(quotation);
        await _context.SaveChangesAsync();
        return (await GetQuotationsAsync(request.Id, supplier: supplier.Id)).Single();
    }
}
