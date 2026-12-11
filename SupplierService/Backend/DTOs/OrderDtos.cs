namespace FarmerService.DTOs;

public class OrderDto
{
    public int Id { get; set; }
    public int SupplyRequestId { get; set; }
    public int QuoteId { get; set; }
    public int SupplierId { get; set; }
    public string ItemName { get; set; } = string.Empty;
    public decimal TotalAmount { get; set; }
    public DateTime? ConfirmedAt { get; set; }
}

public class ConfirmOrderDto
{
    public int SupplyRequestId { get; set; }
    public int QuotationId { get; set; }
}
