using AgriConnect.Contracts.DTOs;
using SupplierService.DTOs;

namespace SupplierService.IServices;

// The controller calls this interface for quotation; Program.cs selects the implementation.
public interface IQuotationService
{
    Task<List<QuotationDto>> GetQuotationsAsync(
        int? request = null,
        int? farmer = null,
        string? district = null,
        int? supplier = null
    );
    Task<QuotationDto> CreateQuotationAsync(CreateQuotationDto dto, UserDto supplier);
}
