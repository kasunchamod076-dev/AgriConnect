namespace AgriConnect.Contracts.DTOs;

// Cross-service workflow contracts for supply requests, supplier quotations, reviews, and deliveries.
<<<<<<< HEAD:SupplierService/Backend/Shared/AgriConnect.Contracts/WorkflowDtos.cs
=======

>>>>>>> feature/farmers:Backend/Shared/AgriConnect.Contracts/WorkflowDtos.cs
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

public class QuotationDto
{
    public int Id { get; set; }
    public int SupplyRequestId { get; set; }
    public int SupplierId { get; set; }
    public string SupplierName { get; set; } = string.Empty;
    public string ItemName { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal TotalPrice { get; set; }
    public int AvailableStock { get; set; }
    public int CurrentStock { get; set; }
    public DateTime EstimatedDelivery { get; set; }
    public string District { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}

public class DeliveryDto
{
    public int Id { get; set; }
    public int SupplyRequestId { get; set; }
    public int QuotationId { get; set; }
    public int SupplierId { get; set; }
    public int FarmerId { get; set; }
    public string ItemName { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public string Address { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime Estimate { get; set; }
    public DateTime PreferredDate { get; set; }
    public string FarmerName { get; set; } = string.Empty;
    public string FarmerPhone { get; set; } = string.Empty;
    public DateTime UpdatedAt { get; set; }
}

public class VerificationDto
{
    public int SupplyRequestId { get; set; }
    public string Status { get; set; } = string.Empty;
    public string Remarks { get; set; } = string.Empty;
    public string ComplianceStatus { get; set; } = string.Empty;
    public int[] ApprovedQuotationIds { get; set; } = Array.Empty<int>();
    public string OfficerName { get; set; } = string.Empty;
    public DateTime VerifiedAt { get; set; }
}

public class AllocationDto
{
    public int RequestId { get; set; }
    public int QuoteId { get; set; }
    public int FarmerId { get; set; }
    public string Address { get; set; } = string.Empty;
    public DateTime PreferredDate { get; set; }
    public string FarmerName { get; set; } = string.Empty;
    public string FarmerPhone { get; set; } = string.Empty;
<<<<<<< HEAD:SupplierService/Backend/Shared/AgriConnect.Contracts/WorkflowDtos.cs
}
=======
}
>>>>>>> feature/farmers:Backend/Shared/AgriConnect.Contracts/WorkflowDtos.cs
