using AdminService.Data;
using AdminService.IServices;
using AgriConnect.Contracts.DTOs;
using AgriConnect.Hosting;
using Microsoft.EntityFrameworkCore;

namespace AdminService.Services;

public class ReportsService : IReportsService
{
    private readonly AdminDbContext _context;
    private readonly PeerClient _peers;

    public ReportsService(AdminDbContext context, PeerClient peers)
    {
        _context = context;
        _peers = peers;
    }

    public async Task<ReportDto> GetSystemReportAsync()
    {
        var report = new ReportDto();
        report.Metrics.Add(
            new MetricDto
            {
                Label = "Active accounts",
                Value = await _context.Users.CountAsync(u => u.IsActive),
            }
        );
        report.Metrics.Add(
            new MetricDto
            {
                Label = "Farmers",
                Value = await _context.Users.CountAsync(u => u.Role.Name == AgriConnect.Contracts.Enums.RoleNames.Farmer && u.IsActive),
            }
        );
        report.Metrics.Add(
            new MetricDto
            {
                Label = "Suppliers",
                Value = await _context.Users.CountAsync(u => u.Role.Name == AgriConnect.Contracts.Enums.RoleNames.Supplier && u.IsActive),
            }
        );
        report.Metrics.Add(
            new MetricDto
            {
                Label = "Officers",
                Value = await _context.Users.CountAsync(u => u.Role.Name == AgriConnect.Contracts.Enums.RoleNames.Officer && u.IsActive),
            }
        );
        report.Events = await GetAuditLogsAsync();

        // Ask the owner for each figure instead of joining four private databases. Graceful handling if one is down.
        var services = new[] { "farmer", "supplier", "officer" };
        foreach (var s in services)
        {
            try
            {
                var source = await _peers.GetAsync<ReportDto>(s, "report");
                if (source != null)
                {
                    report.Metrics.AddRange(source.Metrics);
                    report.Events.AddRange(source.Events);
                    report.Breakdowns.AddRange(source.Breakdowns);
                }
            }
            catch
            {
                report.Events.Add(new ActivityDto
                {
                    At = DateTime.UtcNow,
                    Area = char.ToUpper(s[0]) + s.Substring(1),
                    Action = "Service alert",
                    Detail = $"{char.ToUpper(s[0]) + s.Substring(1)} service connection temporarily unavailable.",
                });
            }
        }
        report.Events = report.Events.OrderByDescending(e => e.At).Take(80).ToList();
        return report;
    }

    public async Task<List<SupplyRequestDto>> GetAllRequestsAsync()
    {
        try
        {
            return await _peers.GetAsync<List<SupplyRequestDto>>("farmer", "requests");
        }
        catch
        {
            return new List<SupplyRequestDto>();
        }
    }

    public async Task<List<QuotationDto>> GetAllQuotesAsync()
    {
        try
        {
            return await _peers.GetAsync<List<QuotationDto>>("supplier", "quotes");
        }
        catch
        {
            return new List<QuotationDto>();
        }
    }

    public async Task<List<DeliveryDto>> GetAllDeliveriesAsync()
    {
        try
        {
            return await _peers.GetAsync<List<DeliveryDto>>("supplier", "deliveries");
        }
        catch
        {
            return new List<DeliveryDto>();
        }
    }

    public async Task<List<ActivityDto>> GetAuditLogsAsync()
    {
        return await _context
            .AuditLogs.AsNoTracking()
            .OrderByDescending(l => l.Timestamp)
            .Take(25)
            .Select(l => new ActivityDto
            {
                At = l.Timestamp,
                Area = "Accounts",
                Action = l.Action,
                Detail = l.Details,
            })
            .ToListAsync();
    }
}
