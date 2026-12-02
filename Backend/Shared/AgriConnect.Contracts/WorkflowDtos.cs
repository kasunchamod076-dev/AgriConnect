namespace AgriConnect.Contracts.DTOs;

// Cross-service workflow contracts for supply requests, supplier quotations, reviews, and deliveries.

public class SupplyRequestDto
{
    public int Id { get; set; }
    public int FarmerId { get; set; }
    public string FarmerName { get; set; } = string.Empty;
    public string ItemName { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public string Unit { get; set; } = string.Empty;
    public string District { get; set; } = string.Empty;
    public string DeliveryLocation { get; set; } = string.Empty;
    public DateTime PreferredDate { get; set; }
    public int AssignedOfficerId { get; set; }
    public string Status { get; set; } = string.Empty;
    public bool HasQuoted { get; set; }
    public DateTime CreatedAt { get; set; }
}