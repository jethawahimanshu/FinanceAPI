namespace FinanceAPI.Dtos;

/// <summary>
/// DTO for API response when order is successfully created.
/// Clients receive this JSON after POSTing to /api/orders.
/// </summary>
public class OrderResponse
{
    public int Id { get; set; }
    public int AccountId { get; set; }
    public string OrderType { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public decimal TotalValue { get; set; }
    public List<OrderItemResponse> Items { get; set; } = new();
    public DateTime CreatedAt { get; set; }
}

/// <summary>
/// DTO for an order item in response
/// </summary>
public class OrderItemResponse
{
    public int Id { get; set; }
    public string SecuritySymbol { get; set; } = string.Empty;
    public decimal Quantity { get; set; }
    public decimal PricePerShare { get; set; }
    public decimal ItemTotal { get; set; }
}
