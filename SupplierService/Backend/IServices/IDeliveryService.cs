using AgriConnect.Contracts.DTOs;
using SupplierService.DTOs;

namespace SupplierService.IServices;

// The controller calls this interface for delivery; Program.cs selects the implementation.
public interface IDeliveryService
{
    Task<List<DeliveryDto>> GetDeliveriesAsync(
        int? farmer = null,
        int? supplier = null,
        int? request = null
    );
    Task<DeliveryDto> AllocateAsync(AllocationDto dto);
    Task<bool> UpdateStatusAsync(int id, UpdateDeliveryStatusDto dto, int supplierId);
}
