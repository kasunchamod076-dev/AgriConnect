using AgriConnect.Contracts.DTOs;
using AgriConnect.Hosting;
using Microsoft.EntityFrameworkCore;
using SupplierService.Data;
using SupplierService.DTOs;
using SupplierService.IServices;
using SupplierService.Models;

namespace SupplierService.Services;

public class SupplierDashboardService : ISupplierDashboardService
{
    private readonly SupplierDbContext _context;
    private readonly IInventoryService _inventory;
    private readonly IQuotationService _quotations;
    private readonly IDeliveryService _deliveries;
    private readonly PeerClient _peers;

    public SupplierDashboardService(
        SupplierDbContext context,
        IInventoryService inventory,
        IQuotationService quotations,
        IDeliveryService deliveries,
        PeerClient peers
    )
    {
        _context = context;
        _inventory = inventory;
        _quotations = quotations;
        _deliveries = deliveries;
        _peers = peers;
    }

    public async Task<SupplierDashboardDto> GetDashboardAsync(UserDto user)
    {
        var district = Uri.EscapeDataString(user.District);
        var requests = await _peers.TryGetAsync(
            "farmer",
            "requests?district=" + district,
            new List<SupplyRequestDto>()
        );
        var decisions = await _peers.TryGetAsync(
            "officer",
            "decisions?district=" + district,
            new List<VerificationDto>()
        );
        var quotes = await _quotations.GetQuotationsAsync(supplier: user.Id);
        var deliveries = await _deliveries.GetDeliveriesAsync(supplier: user.Id);
        var dashboard = new SupplierDashboardDto
        {
            Inventory = await _inventory.GetSupplierItemsAsync(user.Id),
        };
        // Deliveries: include confirmed or active deliveries
        dashboard.Deliveries = deliveries.FindAll(d =>
            requests.Any(r => r.Id == d.SupplyRequestId && (r.Status == "OrderConfirmed" || r.Status == "Confirmed" || r.Status == "Completed"))
        );
        dashboard.Inbox = requests.FindAll(r =>
            r.Status != "Completed" && r.Status != "OrderConfirmed" && r.Status != "Confirmed"
            && !decisions.Any(d => d.SupplyRequestId == r.Id && d.Status == "Rejected")
        );
        foreach (var req in dashboard.Inbox)
        {
            req.HasQuoted = quotes.Any(q => q.SupplyRequestId == req.Id);
        }
        foreach (var q in quotes.OrderByDescending(q => q.Id))
        {
            var review = decisions.Find(d => d.SupplyRequestId == q.SupplyRequestId);
            string status = "In review";
            string remarks = review?.Remarks ?? string.Empty;
            if (dashboard.Deliveries.Any(d => d.QuotationId == q.Id))
                status = "Accepted";
            else if (review != null)
            {
                if (review.Status == "Rejected" || !review.ApprovedQuotationIds.Contains(q.Id))
                    status = "Rejected";
                else if (requests.Any(r => r.Id == q.SupplyRequestId && (r.Status == "OrderConfirmed" || r.Status == "Confirmed" || r.Status == "Completed")))
                    status = "Not selected";
                else
                    status = "Approved by officer";
            }
            dashboard.Quotes.Add(new SupplierOfferDto { Offer = q, Status = status, OfficerRemarks = remarks });
        }
        return dashboard;
    }

    public async Task<ReportDto> GetReportAsync()
    {
        var report = new ReportDto();
        var quotes = await _context.Quotations.AsNoTracking().ToListAsync();
        var deliveries = await _context.Deliveries.AsNoTracking().ToListAsync();

        report.Metrics.Add(
            new MetricDto { Label = "Quotations", Value = quotes.Count }
        );
        report.Metrics.Add(
            new MetricDto
            {
                Label = "Delivered",
                Value = deliveries.Count(d => d.Status == "Delivered"),
            }
        );
        report.Metrics.Add(
            new MetricDto
            {
                Label = "Deliveries in progress",
                Value = deliveries.Count(d => d.Status != "Delivered"),
            }
        );

        // Add breakdowns for analytics
        report.Breakdowns.Add(new BreakdownDto
        {
            Category = "Deliveries",
            Status = "Pending",
            Count = deliveries.Count(d => d.Status is "Pending" or "Processing")
        });
        report.Breakdowns.Add(new BreakdownDto
        {
            Category = "Deliveries",
            Status = "Dispatched",
            Count = deliveries.Count(d => d.Status is "Dispatched" or "Shipped")
        });
        report.Breakdowns.Add(new BreakdownDto
        {
            Category = "Deliveries",
            Status = "InTransit",
            Count = deliveries.Count(d => d.Status is "InTransit" or "In transit")
        });
        report.Breakdowns.Add(new BreakdownDto
        {
            Category = "Deliveries",
            Status = "Delivered",
            Count = deliveries.Count(d => d.Status == "Delivered")
        });
        report.Events.AddRange(
            await _context
                .Quotations.OrderByDescending(q => q.Id)
                .Take(25)
                .Select(q => new ActivityDto
                {
                    At = q.CreatedAt,
                    Area = "Supplier",
                    Action = "Quotation submitted",
                    Detail = q.Supplier.CompanyName + " · " + q.ItemName,
                })
                .ToListAsync()
        );
        report.Events.AddRange(
            await _context
                .InventoryItems.OrderByDescending(i => i.UpdatedAt)
                .Take(20)
                .Select(i => new ActivityDto
                {
                    At = i.UpdatedAt,
                    Area = "Supplier",
                    Action = "Stock updated",
                    Detail = i.ProductName + " · " + i.Supplier.CompanyName,
                })
                .ToListAsync()
        );
        var recent = await _context
            .Deliveries.Include(d => d.Quotation)
            .OrderByDescending(d => d.DeliveredAt ?? d.ShippedAt ?? d.CreatedAt)
            .Take(25)
            .ToListAsync();
        foreach (var d in recent)
            report.Events.Add(
                new ActivityDto
                {
                    At = d.DeliveredAt ?? d.ShippedAt ?? d.CreatedAt,
                    Area = "Supplier",
                    Action = "Delivery: " + d.Status,
                    Detail = $"Request {d.SupplyRequestId} · {d.Quotation.ItemName}",
                }
            );
        return report;
    }
}
