using AgriConnect.Contracts.DTOs;
using AgriConnect.Hosting;
using Microsoft.EntityFrameworkCore;
using SupplierService.Data;
using SupplierService.DTOs;
using SupplierService.IServices;
using SupplierService.Models;

namespace SupplierService.Services;

public class DeliveryService : IDeliveryService
{
    private readonly SupplierDbContext _context;
    private readonly PeerClient _peers;

    public DeliveryService(SupplierDbContext context, PeerClient peers)
    {
        _context = context;
        _peers = peers;
    }

    public async Task<List<DeliveryDto>> GetDeliveriesAsync(
        int? farmer = null,
        int? supplier = null,
        int? request = null
    )
    {
        return await _context
            .Deliveries.AsNoTracking()
            .Where(d =>
                (farmer == null || d.FarmerId == farmer)
                && (supplier == null || d.SupplierId == supplier)
                && (request == null || d.SupplyRequestId == request)
            )
            .OrderByDescending(d => d.Id)
            .Select(d => new DeliveryDto
            {
                Id = d.Id,
                SupplyRequestId = d.SupplyRequestId,
                QuotationId = d.QuotationId,
                SupplierId = d.SupplierId,
                FarmerId = d.FarmerId,
                ItemName = d.Quotation.ItemName,
                Quantity = d.Quotation.Quantity,
                Address = d.DeliveryAddress,
                Status = d.Status,
                Estimate = d.Quotation.EstimatedDelivery,
                PreferredDate = d.PreferredDate,
                FarmerName = d.FarmerName,
                FarmerPhone = d.FarmerPhone,
                UpdatedAt = d.DeliveredAt ?? d.ShippedAt ?? d.CreatedAt,
            })
            .ToListAsync();
    }

    public async Task<DeliveryDto> AllocateAsync(AllocationDto dto)
    {
        var previous = (await GetDeliveriesAsync(request: dto.RequestId)).SingleOrDefault();
        if (previous != null)
        {
            if (previous.QuotationId != dto.QuoteId)
                throw Problem.Conflict(
                    "A different offer was already allocated. Finish confirming the original selection."
                );
            return previous;
        }
        var quote =
            await _context.Quotations.SingleOrDefaultAsync(q =>
                q.Id == dto.QuoteId
                && q.SupplyRequestId == dto.RequestId
                && q.FarmerId == dto.FarmerId
            ) ?? throw Problem.Missing("Matching offer");
        bool isActive = true;
        try
        {
            isActive = await _peers.GetAsync<bool>("admin", $"active/{quote.SupplierId}");
        }
        catch (HttpRequestException) { }
        catch (TaskCanceledException) { }
        if (!isActive)
            throw Problem.Conflict("That supplier is inactive. Choose another approved offer.");
        var item =
            await _context.InventoryItems.FindAsync(quote.InventoryItemId)
            ?? throw Problem.Missing("Quoted stock");
        if (item.Quantity < quote.Quantity)
            throw Problem.Conflict(
                "Stock changed. Choose another approved offer or ask the supplier to restock."
            );
        item.Quantity -= quote.Quantity;
        item.UpdatedAt = DateTime.UtcNow;
        _context.Deliveries.Add(
            new Delivery
            {
                SupplyRequestId = quote.SupplyRequestId,
                QuotationId = quote.Id,
                SupplierId = quote.SupplierId,
                FarmerId = quote.FarmerId,
                DeliveryAddress = dto.Address,
                PreferredDate = dto.PreferredDate,
                FarmerName = dto.FarmerName,
                FarmerPhone = dto.FarmerPhone,
                Status = "Pending",
            }
        );
        // Stock and delivery are saved together. The request ID is unique in Deliveries.
        await _context.SaveChangesAsync();
        return (await GetDeliveriesAsync(request: dto.RequestId)).Single();
    }

    public async Task<bool> UpdateStatusAsync(int id, UpdateDeliveryStatusDto dto, int supplierId)
    {
        var delivery = await _context.Deliveries.SingleOrDefaultAsync(d =>
            d.Id == id && d.SupplierId == supplierId
        );
        if (delivery == null)
            return false;
        if (
            !await _peers.GetAsync<bool>(
                "farmer",
                $"confirmed?request={delivery.SupplyRequestId}&quote={delivery.QuotationId}"
            )
        )
            throw Problem.Conflict("The farmer has not finished confirming this order.");
        string current = delivery.Status;
        string target = dto.Status;

        bool isValid = (current is "Pending" or "Processing" && target is "Dispatched" or "Shipped")
            || (current is "Dispatched" or "Shipped" && target is "InTransit" or "In transit" or "Delivered")
            || (current is "InTransit" or "In transit" && target is "Delivered")
            || (current is "Pending" or "Processing" && target is "Delivered"); // fallback for direct complete

        if (!isValid)
            throw Problem.Conflict(
                "Delivery must progress from Pending to Dispatched to InTransit to Delivered."
            );

        if (target is "Dispatched" or "Shipped")
            delivery.ShippedAt = DateTime.UtcNow;
        else if (target is "Delivered")
            delivery.DeliveredAt = DateTime.UtcNow;

        delivery.Status = target == "In transit" ? "InTransit" : target;
        await _context.SaveChangesAsync();
        return true;
    }
}
