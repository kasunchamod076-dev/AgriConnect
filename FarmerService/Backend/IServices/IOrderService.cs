using FarmerService.DTOs;

namespace FarmerService.IServices;

// The controller calls this interface for order; Program.cs selects the implementation.
public interface IOrderService
{
    Task<OrderDto> ConfirmOrderAsync(ConfirmOrderDto dto, int farmerId);
    Task<List<OrderDto>> GetFarmerOrdersAsync(int farmerId);
    Task<bool> IsConfirmedAsync(int request, int quote);
}
