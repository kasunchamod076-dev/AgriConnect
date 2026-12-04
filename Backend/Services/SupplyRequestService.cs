using AgriConnect.Contracts.DTOs;
using AgriConnect.Hosting;
using FarmerService.Data;
using FarmerService.DTOs;
using FarmerService.IServices;
using FarmerService.Models;
using Microsoft.EntityFrameworkCore;

namespace FarmerService.Services;

public class SupplyRequestService : ISupplyRequestService
{
    private readonly FarmerDbContext _context;
    private readonly PeerClient _peers;

    public SupplyRequestService(FarmerDbContext context, PeerClient peers)
    {
        _context = context;
        _peers = peers;
    }

    public async Task<List<SupplyRequestDto>> GetRequestsAsync(
        int? id = null,
        int? farmer = null,
        int? officer = null,
        string? district = null
    )
    {
        var result = await _context
            .SupplyRequests.AsNoTracking()
            .Where(r =>
                (id == null || r.Id == id)
                && (farmer == null || r.FarmerId == farmer)
                && (
                    officer != null && district != null
                        ? r.District == district && (r.AssignedOfficerId == officer || r.AssignedOfficerId == 0)
                        : (officer == null || r.AssignedOfficerId == officer)
                            && (district == null || r.District == district)
                )
            )
            .OrderByDescending(r => r.Id)
            .Select(r => new SupplyRequestDto
            {
                Id = r.Id,
                FarmerId = r.FarmerId,
                FarmerName = r.Farmer.FullName,
                ItemName = r.ItemName,
                Quantity = r.Quantity,
                Unit = r.Unit,
                District = r.District,
                DeliveryLocation = r.DeliveryLocation,
                PreferredDate = r.PreferredDate,
                AssignedOfficerId = r.AssignedOfficerId,
                Status = r.Status,
                CreatedAt = r.CreatedAt,
            })
            .ToListAsync();

        if (result.Any(r => r.Status is "OrderConfirmed" or "Confirmed"))
        {
            try
            {
                var deliveries = await _peers.GetAsync<List<DeliveryDto>>("supplier", "deliveries");
                foreach (var r in result)
                {
                    if (deliveries.Any(d => d.SupplyRequestId == r.Id && d.Status == "Delivered"))
                    {
                        r.Status = "Completed";
                    }
                }
            }
            catch { }
        }

        return result;
    }

    public async Task<SupplyRequestDto> CreateRequestAsync(
        CreateSupplyRequestDto dto,
        UserDto farmer
    )
    {
        var district = Rules.District(dto.District);
        Rules.Quantity(dto.Quantity);
        Rules.Need(
            dto.PreferredDate.Date >= Rules.Today,
            "Preferred delivery date cannot be in the past."
        );
        // Look up the officer on the server when AdminService is running; otherwise leave unassigned in standalone mode.
        int officerId = 0;
        try
        {
            officerId = await _peers.GetAsync<int>(
                "admin",
                "officer?district=" + Uri.EscapeDataString(district)
            );
        }
        catch (HttpRequestException) { }
        catch (TaskCanceledException) { }
        var request = new SupplyRequest
        {
            FarmerId = farmer.Id,
            ItemName = Rules.Text(dto.ItemName, 100, "Item"),
            Quantity = dto.Quantity,
            Unit = Rules.Unit(dto.Unit),
            District = district,
            DeliveryLocation = Rules.Text(dto.DeliveryLocation, 200, "Delivery address"),
            PreferredDate = dto.PreferredDate.Date,
            AssignedOfficerId = officerId,
            Status = "Submitted",
        };
        await _context.EnsureProfileAsync(farmer);
        _context.SupplyRequests.Add(request);
        await _context.SaveChangesAsync();
        return (await GetRequestsAsync(id: request.Id)).Single();
    }

    public async Task<List<RequestProgressDto>> GetFarmerRequestsAsync(int farmerId)
    {
        var requests = await GetRequestsAsync(farmer: farmerId);
        var result = new List<RequestProgressDto>();
        if (requests.Count == 0)
            return result;
        var orders = await _context
            .Orders.AsNoTracking()
            .Where(o => o.FarmerId == farmerId)
            .ToDictionaryAsync(o => o.SupplyRequestId);
        var reviews = await _peers.TryGetAsync(
            "officer",
            $"decisions?farmer={farmerId}",
            new List<VerificationDto>()
        );
        var quotes = await _peers.TryGetAsync(
            "supplier",
            $"quotes?farmer={farmerId}",
            new List<QuotationDto>()
        );
        var deliveries = await _peers.TryGetAsync(
            "supplier",
            $"deliveries?farmer={farmerId}",
            new List<DeliveryDto>()
        );
        foreach (var request in requests)
        {
            var decision = reviews.Find(d => d.SupplyRequestId == request.Id);
            var bids = quotes.FindAll(q => q.SupplyRequestId == request.Id);
            var order = orders.GetValueOrDefault(request.Id);
            var delivery = deliveries.Find(d => d.SupplyRequestId == request.Id);
            string reqStatus = "Submitted";
            if (delivery?.Status == "Delivered")
                reqStatus = "Completed";
            else if (order != null)
                reqStatus = "OrderConfirmed";
            else if (decision != null)
                reqStatus = decision.Status; // "Approved" or "Rejected"
            else if (bids.Count > 0)
                reqStatus = "QuotationsReceived";

            result.Add(
                new RequestProgressDto
                {
                    Request = request,
                    Decision = decision,
                    Status = reqStatus,
                    // Hide prices until the officer approves the relevant offers.
                    Offers = bids.FindAll(q =>
                        decision?.ApprovedQuotationIds.Contains(q.Id) == true
                    ),
                    Order = order == null ? null : OrderService.ToDto(order, request.ItemName),
                    Delivery = delivery,
                }
            );
        }
        return result;
    }
}
