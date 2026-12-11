using AgriConnect.Contracts.DTOs;
using AgriConnect.Hosting;
using FarmerService.Data;
using FarmerService.DTOs;
using FarmerService.IServices;
using FarmerService.Models;
using Microsoft.EntityFrameworkCore;

namespace FarmerService.Services;

public class DashboardService : IDashboardService
{
    private readonly ISupplyRequestService _requests;
    private readonly ICropListingService _crops;
    private readonly FarmerDbContext _context;
    private readonly PeerClient _peers;

    public DashboardService(
        ISupplyRequestService requests,
        ICropListingService crops,
        FarmerDbContext context,
        PeerClient peers
    )
    {
        _requests = requests;
        _crops = crops;
        _context = context;
        _peers = peers;
    }

    public async Task<FarmerDashboardDto> GetDashboardAsync(int farmerId)
    {
        return new FarmerDashboardDto
        {
            Requests = await _requests.GetFarmerRequestsAsync(farmerId),
            Crops = await _crops.GetListingsAsync(farmerId),
        };
    }

    public async Task<ReportDto> GetReportAsync()
    {
        var report = new ReportDto();
        report.Metrics.Add(
            new MetricDto
            {
                Label = "Supply requests",
                Value = await _context.SupplyRequests.CountAsync(),
            }
        );
        report.Metrics.Add(
            new MetricDto { Label = "Confirmed orders", Value = await _context.Orders.CountAsync() }
        );
        report.Metrics.Add(
            new MetricDto
            {
                Label = "Order value (LKR)",
                Value = await _context.Orders.SumAsync(o => (decimal?)o.TotalAmount) ?? 0,
            }
        );
        report.Metrics.Add(
            new MetricDto
            {
                Label = "Open crop listings",
                Value = await _context.CropListings.CountAsync(c => c.IsAvailable),
            }
        );

        var allRequests = await _context.SupplyRequests.AsNoTracking().ToListAsync();
        var allOrders = await _context.Orders.AsNoTracking().ToListAsync();

        List<QuotationDto> quotes = new();
        List<VerificationDto> decisions = new();
        List<DeliveryDto> deliveries = new();
        try { quotes = await _peers.GetAsync<List<QuotationDto>>("supplier", "quotes"); } catch { }
        try { decisions = await _peers.GetAsync<List<VerificationDto>>("officer", "decisions"); } catch { }
        try { deliveries = await _peers.GetAsync<List<DeliveryDto>>("supplier", "deliveries"); } catch { }

        var computedStatuses = allRequests.Select(r =>
        {
            if (deliveries.Any(d => d.SupplyRequestId == r.Id && d.Status == "Delivered"))
                return "Completed";
            if (allOrders.Any(o => o.SupplyRequestId == r.Id) || r.Status is "OrderConfirmed" or "Confirmed")
                return "OrderConfirmed";
            var dec = decisions.Find(d => d.SupplyRequestId == r.Id);
            if (dec != null)
                return dec.Status; // "Approved" or "Rejected"
            if (quotes.Any(q => q.SupplyRequestId == r.Id))
                return "QuotationsReceived";
            return "Submitted";
        }).ToList();

        report.Breakdowns.Add(new BreakdownDto
        {
            Category = "Requests",
            Status = "Submitted",
            Count = computedStatuses.Count(s => s == "Submitted")
        });
        report.Breakdowns.Add(new BreakdownDto
        {
            Category = "Requests",
            Status = "QuotationsReceived",
            Count = computedStatuses.Count(s => s == "QuotationsReceived")
        });
        report.Breakdowns.Add(new BreakdownDto
        {
            Category = "Requests",
            Status = "UnderOfficerReview",
            Count = computedStatuses.Count(s => s == "UnderOfficerReview")
        });
        report.Breakdowns.Add(new BreakdownDto
        {
            Category = "Requests",
            Status = "Approved",
            Count = computedStatuses.Count(s => s == "Approved")
        });
        report.Breakdowns.Add(new BreakdownDto
        {
            Category = "Requests",
            Status = "Rejected",
            Count = computedStatuses.Count(s => s == "Rejected")
        });
        report.Breakdowns.Add(new BreakdownDto
        {
            Category = "Requests",
            Status = "OrderConfirmed",
            Count = computedStatuses.Count(s => s == "OrderConfirmed")
        });
        report.Breakdowns.Add(new BreakdownDto
        {
            Category = "Requests",
            Status = "Completed",
            Count = computedStatuses.Count(s => s == "Completed")
        });
        // Recent activity is bounded; totals above cover every order.
        var orders = await _context
            .Orders.Include(o => o.SupplyRequest)
            .OrderByDescending(o => o.Id)
            .Take(25)
            .ToListAsync();
        foreach (var o in orders)
            report.Events.Add(
                new ActivityDto
                {
                    At = o.CreatedAt,
                    Area = "Farmer",
                    Action = "Order confirmed",
                    Detail = $"Order {o.Id} · {o.SupplyRequest.ItemName} · LKR {o.TotalAmount:N2}",
                }
            );
        report.Events.AddRange(
            await _context
                .SupplyRequests.OrderByDescending(r => r.Id)
                .Take(25)
                .Select(r => new ActivityDto
                {
                    At = r.CreatedAt,
                    Area = "Farmer",
                    Action = "Request submitted",
                    Detail = r.ItemName + " · " + r.District,
                })
                .ToListAsync()
        );
        report.Events.AddRange(
            await _context
                .CropListings.OrderByDescending(c => c.UpdatedAt)
                .Take(20)
                .Select(c => new ActivityDto
                {
                    At = c.UpdatedAt,
                    Area = "Farmer",
                    Action = c.IsAvailable ? "Harvest listed" : "Listing closed",
                    Detail = c.CropName + " · " + c.Farmer.Location,
                })
                .ToListAsync()
        );
        return report;
    }
}
