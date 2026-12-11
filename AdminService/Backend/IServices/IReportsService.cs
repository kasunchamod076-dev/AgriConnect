using AgriConnect.Contracts.DTOs;

namespace AdminService.IServices;

// The controller calls this interface for reports; Program.cs selects the implementation.
public interface IReportsService
{
    Task<ReportDto> GetSystemReportAsync();
    Task<List<ActivityDto>> GetAuditLogsAsync();
    Task<List<SupplyRequestDto>> GetAllRequestsAsync();
    Task<List<QuotationDto>> GetAllQuotesAsync();
    Task<List<DeliveryDto>> GetAllDeliveriesAsync();
}
