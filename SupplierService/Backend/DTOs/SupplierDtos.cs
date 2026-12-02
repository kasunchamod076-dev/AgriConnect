using AgriConnect.Contracts.DTOs;

namespace SupplierService.DTOs;

// These request and response shapes cross the HTTP boundary, not the database entities.
public class CreateInventoryDto
{
    public string ProductName { get; set; } = string.Empty;
    public string Category { get; set; } = "General";
    public int Quantity { get; set; }
    public string Unit { get; set; } = string.Empty;
    public decimal UnitPrice { get; set; }
}

public class UpdateInventoryDto
{
    public string? Category { get; set; }
    [System.Text.Json.Serialization.JsonRequired]
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
}

public class InventoryDto
{
    public int Id { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public string Category { get; set; } = "General";
    public int Quantity { get; set; }
    public string Unit { get; set; } = string.Empty;
    public decimal UnitPrice { get; set; }
}

public class CreateQuotationDto
{
    public int RequestId { get; set; }
    public int InventoryId { get; set; }
    public decimal UnitPrice { get; set; }
    public DateTime EstimatedDelivery { get; set; }
}

public class UpdateDeliveryStatusDto
{
    public string Status { get; set; } = string.Empty;
}

public class SupplierOfferDto
{
    public QuotationDto Offer { get; set; } = new();
    public string Status { get; set; } = string.Empty;
    public string OfficerRemarks { get; set; } = string.Empty;
}

public class SupplierDashboardDto
{
    public List<InventoryDto> Inventory { get; set; } = new();
    public List<SupplyRequestDto> Inbox { get; set; } = new();
    public List<SupplierOfferDto> Quotes { get; set; } = new();
    public List<DeliveryDto> Deliveries { get; set; } = new();
}
