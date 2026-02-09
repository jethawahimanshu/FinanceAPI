namespace FinanceAPI.Models;

/// <summary>
/// Represents a buy/sell order for securities.
/// An order can contain multiple items (e.g., buy 10 shares of AAPL and 5 of MSFT in one order).
/// </summary>
public class Order
{
    public int Id { get; set; }
    
    /// <summary>
    /// Client/Account ID placing the order
    /// </summary>
    public int AccountId { get; set; }
    
    /// <summary>
    /// Order type: "Buy" or "Sell"
    /// </summary>
    public string OrderType { get; set; } = string.Empty; // "Buy" or "Sell"
    
    /// <summary>
    /// Order status: "Pending", "Filled", "Rejected", "Cancelled"
    /// </summary>
    public string Status { get; set; } = "Pending";
    
    /// <summary>
    /// Total order value (sum of item costs)
    /// </summary>
    public decimal TotalValue { get; set; }
    
    /// <summary>
    /// Individual items in this order (securities being bought/sold)
    /// Navigation property for EF Core relationships
    /// </summary>
    public List<OrderItem> Items { get; set; } = new();
    
    /// <summary>
    /// When order was placed
    /// </summary>
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    
    /// <summary>
    /// When order was executed/filled
    /// </summary>
    public DateTime? FilledAt { get; set; }
}
