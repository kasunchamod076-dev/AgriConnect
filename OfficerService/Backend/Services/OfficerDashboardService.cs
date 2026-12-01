using AgriConnect.Contracts.DTOs;
using AgriConnect.Hosting;
using Microsoft.EntityFrameworkCore;
using OfficerService.Data;
using OfficerService.DTOs;
using OfficerService.IServices;
using OfficerService.Models;

namespace OfficerService.Services;

public class OfficerDashboardService : IOfficerDashboardService
{
    private readonly OfficerDbContext _context;
    private readonly IVerificationService _verifications;
    private readonly PeerClient _peers;

    public OfficerDashboardService(
        OfficerDbContext context,
        IVerificationService verifications,
        PeerClient peers
    )
    {
        _context = context;
        _verifications = verifications;
        _peers = peers;
    }

    public async Task<OfficerDashboardDto> GetDashboardAsync(UserDto officer)
    {
        var requests = await _peers.TryGetAsync(
            "farmer",
            $"requests?officer={officer.Id}&district={Uri.EscapeDataString(officer.District)}",
            new List<SupplyRequestDto>()
        );
        var quotes = await _peers.TryGetAsync(
            "supplier",
            "quotes?district=" + Uri.EscapeDataString(officer.District),
            new List<QuotationDto>()
        );
        var dashboard = new OfficerDashboardDto
        {
            History = await _verifications.GetVerificationsAsync(officer: officer.Id),
        };
        foreach (var request in requests)
        {
            if (
                request.Status is "OrderConfirmed" or "Confirmed" or "Completed"
                || dashboard.History.Any(v => v.SupplyRequestId == request.Id)
            )
                continue;

            var offers = quotes.FindAll(q => q.SupplyRequestId == request.Id);
            foreach (var q in offers)
            {
                try
                {
                    q.CurrentStock = await _peers.GetAsync<int>(
                        "supplier",
                        $"inventory/stock?supplierId={q.SupplierId}&productName={Uri.EscapeDataString(q.ItemName)}&unit={Uri.EscapeDataString(request.Unit)}"
                    );
                }
                catch
                {
                    q.CurrentStock = q.AvailableStock;
                }
            }

            dashboard.Pending.Add(
                new ReviewItemDto
                {
                    Request = request,
                    Offers = offers,
                }
            );
        }

        var approvedVerifications = dashboard.History.FindAll(v => v.Status == "Approved");
        if (approvedVerifications.Count > 0)
        {
            List<DeliveryDto> deliveries = new();
            try
            {
                deliveries = await _peers.GetAsync<List<DeliveryDto>>("supplier", "deliveries");
            }
            catch { }

            foreach (var v in approvedVerifications)
            {
                var req = requests.Find(r => r.Id == v.SupplyRequestId);
                var del = deliveries.Find(d => d.SupplyRequestId == v.SupplyRequestId);
                dashboard.Compliance.Add(new ComplianceMonitoringDto
                {
                    SupplyRequestId = v.SupplyRequestId,
                    ItemName = req?.ItemName ?? (del?.ItemName ?? "Item"),
                    Quantity = req?.Quantity ?? (del?.Quantity ?? 0),
                    Unit = req?.Unit ?? "kg",
                    FarmerName = req?.FarmerName ?? (del?.FarmerName ?? "Farmer"),
                    District = req?.District ?? officer.District,
                    DeliveryAddress = req?.DeliveryLocation ?? (del?.Address ?? "Delivery address"),
                    ComplianceStatus = v.ComplianceStatus,
                    Remarks = v.Remarks,
                    DeliveryStatus = del?.Status ?? "Pending",
                    EstimatedDelivery = del?.Estimate ?? (req?.PreferredDate ?? DateTime.UtcNow),
                    VerifiedAt = v.VerifiedAt,
                });
            }
        }
        return dashboard;
    }

    public async Task<List<AssignedFarmerDto>> GetAssignedFarmersAsync(UserDto officer)
    {
        // FarmerService reads its own database. Only this officer's assignments are requested.
        var requests = await _peers.TryGetAsync(
            "farmer",
            $"requests?officer={officer.Id}&district={Uri.EscapeDataString(officer.District)}",
            new List<SupplyRequestDto>()
        );
        return requests
            .GroupBy(r => r.FarmerId)
            .Select(group => new AssignedFarmerDto
            {
                FarmerName = group.First().FarmerName,
                District = group.First().District,
                RequestCount = group.Count(),
            })
            .OrderBy(f => f.FarmerName)
            .ToList();
    }

    public async Task<ReportDto> GetReportAsync()
    {
        var report = new ReportDto();
        report.Metrics.Add(
            new MetricDto
            {
                Label = "Approved requests",
                Value = await _context.Verifications.CountAsync(v => v.Status == "Approved"),
            }
        );
        report.Metrics.Add(
            new MetricDto
            {
                Label = "Rejected requests",
                Value = await _context.Verifications.CountAsync(v => v.Status == "Rejected"),
            }
        );

        report.Breakdowns.Add(new BreakdownDto
        {
            Category = "Verifications",
            Status = "Approved",
            Count = await _context.Verifications.CountAsync(v => v.Status == "Approved")
        });
        report.Breakdowns.Add(new BreakdownDto
        {
            Category = "Verifications",
            Status = "Rejected",
            Count = await _context.Verifications.CountAsync(v => v.Status == "Rejected")
        });
        report.Events.AddRange(
            await _context
                .Verifications.OrderByDescending(v => v.Id)
                .Take(25)
                .Select(v => new ActivityDto
                {
                    At = v.VerifiedAt,
                    Area = "Officer",
                    Action = v.Status,
                    Detail = v.District + " · " + v.Remarks,
                })
                .ToListAsync()
        );
        report.Events.AddRange(
            await _context
                .Recommendations.OrderByDescending(n => n.Id)
                .Take(20)
                .Select(n => new ActivityDto
                {
                    At = n.CreatedAt,
                    Area = "Officer",
                    Action = "Recommendation",
                    Detail = n.Title,
                })
                .ToListAsync()
        );
        return report;
    }
}
