using AgriConnect.Contracts.DTOs;

namespace FarmerService.DTOs;

public class CreateSupplyRequestDto
{
    public string ItemName { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public string Unit { get; set; } = string.Empty;
    public string District { get; set; } = string.Empty;
    public string DeliveryLocation { get; set; } = string.Empty;
    public DateTime PreferredDate { get; set; }
}

public class RequestProgressDto
{
    public SupplyRequestDto Request { get; set; } = new();
    public VerificationDto? Decision { get; set; }
    public string Status { get; set; } = string.Empty;
    public List<QuotationDto> Offers { get; set; } = new();
    public OrderDto? Order { get; set; }
    public DeliveryDto? Delivery { get; set; }
}
