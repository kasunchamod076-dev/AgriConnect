using AgriConnect.Contracts.DTOs;
using AgriConnect.Hosting;
using FarmerService.Data;
using FarmerService.DTOs;
using FarmerService.IServices;
using FarmerService.Models;
using Microsoft.EntityFrameworkCore;

namespace FarmerService.Services;

public class OrderService : IOrderService
{
    private readonly FarmerDbContext _context;
    private readonly PeerClient _peers;

    public OrderService(FarmerDbContext context, PeerClient peers)
    {
        _context = context;
        _peers = peers;
    }

    public async Task<OrderDto> ConfirmOrderAsync(ConfirmOrderDto dto, int farmerId)
    {
        var request =
            await _context.SupplyRequests.Include(r => r.Farmer).SingleOrDefaultAsync(r =>
                r.Id == dto.SupplyRequestId && r.FarmerId == farmerId
            ) ?? throw Problem.Missing("Your request");
        var previous = await _context.Orders.SingleOrDefaultAsync(o =>
            o.SupplyRequestId == request.Id
        );
        if (previous != null)
        {
            if (previous.QuotationId != dto.QuotationId)
                throw Problem.Conflict("An order already exists for this request.");
            return ToDto(previous, request.ItemName);
        }
        var review = (
            await _peers.GetAsync<List<VerificationDto>>(
                "officer",
                $"decisions?request={request.Id}"
            )
        ).SingleOrDefault();
        if (review?.Status != "Approved" || !review.ApprovedQuotationIds.Contains(dto.QuotationId))
            throw Problem.Conflict("Select a quotation approved by the assigned officer.");
        var quotes = await _peers.GetAsync<List<QuotationDto>>(
            "supplier",
            $"quotes?request={request.Id}"
        );
        var quote = quotes.Find(q => q.Id == dto.QuotationId) ?? throw Problem.Missing("Quotation");
        // A retry asks for the same allocation. The supplier deducts stock only once.
        await _peers.PostAsync<DeliveryDto>(
            "supplier",
            "allocate",
            new AllocationDto
            {
                RequestId = request.Id,
                QuoteId = quote.Id,
                FarmerId = farmerId,
                Address = request.DeliveryLocation,
                PreferredDate = request.PreferredDate,
                FarmerName = request.Farmer?.FullName ?? string.Empty,
                FarmerPhone = request.Farmer?.Phone ?? string.Empty,
            }
        );
        var order = new Order
        {
            SupplyRequestId = request.Id,
            FarmerId = farmerId,
            SupplierId = quote.SupplierId,
            QuotationId = quote.Id,
            TotalAmount = quote.TotalPrice,
            Status = "OrderConfirmed",
            ConfirmedAt = DateTime.UtcNow,
        };
        request.Status = "OrderConfirmed";
        _context.Orders.Add(order);
        await _context.SaveChangesAsync();
        return ToDto(order, request.ItemName);
    }

    public async Task<List<OrderDto>> GetFarmerOrdersAsync(int farmerId)
    {
        var orders = await _context
            .Orders.AsNoTracking()
            .Include(o => o.SupplyRequest)
            .Where(o => o.FarmerId == farmerId)
            .OrderByDescending(o => o.Id)
            .ToListAsync();
        return orders.Select(o => ToDto(o, o.SupplyRequest.ItemName)).ToList();
    }

    public async Task<bool> IsConfirmedAsync(int request, int quote)
    {
        return await _context.Orders.AnyAsync(o =>
            o.SupplyRequestId == request && o.QuotationId == quote
        );
    }

    internal static OrderDto ToDto(Order order, string itemName)
    {
        return new OrderDto
        {
            Id = order.Id,
            SupplyRequestId = order.SupplyRequestId,
            QuoteId = order.QuotationId,
            SupplierId = order.SupplierId,
            ItemName = itemName,
            TotalAmount = order.TotalAmount,
            ConfirmedAt = order.ConfirmedAt,
        };
    }
}
