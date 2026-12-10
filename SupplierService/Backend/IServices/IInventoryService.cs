using AgriConnect.Contracts.DTOs;
using SupplierService.DTOs;

namespace SupplierService.IServices;

// The controller calls this interface for inventory; Program.cs selects the implementation.
public interface IInventoryService
{
    Task<List<InventoryDto>> GetSupplierItemsAsync(int supplierId);
    Task<IdResponseDto> CreateItemAsync(CreateInventoryDto dto, UserDto supplier);
    Task<bool> UpdateItemAsync(int id, UpdateInventoryDto dto, int supplierId);
    Task<bool> DeleteItemAsync(int id, int supplierId);
}
