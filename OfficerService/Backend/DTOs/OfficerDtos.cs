using AgriConnect.Contracts.DTOs;

namespace OfficerService.DTOs;

// These request and response shapes cross the HTTP boundary, not the database entities.
public class CreateVerificationDto
{
    public int SupplyRequestId { get; set; }
    public string Status { get; set; } = string.Empty;
    public string ComplianceStatus { get; set; } = string.Empty;
    public string Remarks { get; set; } = string.Empty;
    public int[] ApprovedQuotationIds { get; set; } = Array.Empty<int>();
}

public class ReviewItemDto
{
    public SupplyRequestDto Request { get; set; } = new();
    public List<QuotationDto> Offers { get; set; } = new();
}

public class ComplianceMonitoringDto
{
    public int SupplyRequestId { get; set; }
    public string ItemName { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public string Unit { get; set; } = string.Empty;
    public string FarmerName { get; set; } = string.Empty;
    public string District { get; set; } = string.Empty;
    public string DeliveryAddress { get; set; } = string.Empty;
    public string ComplianceStatus { get; set; } = string.Empty;
    public string Remarks { get; set; } = string.Empty;
    public string DeliveryStatus { get; set; } = string.Empty;
    public DateTime EstimatedDelivery { get; set; }
    public DateTime VerifiedAt { get; set; }
}

public class OfficerDashboardDto
{
    public List<ReviewItemDto> Pending { get; set; } = new();
    public List<VerificationDto> History { get; set; } = new();
    public List<ComplianceMonitoringDto> Compliance { get; set; } = new();
}

public class CreateRecommendationDto
{
    public string Title { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
}

public class RecommendationDto
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public string Officer { get; set; } = string.Empty;
    public string District { get; set; } = string.Empty;
}

public class AssignedFarmerDto
{
    public string FarmerName { get; set; } = string.Empty;
    public string District { get; set; } = string.Empty;
    public int RequestCount { get; set; }
}
