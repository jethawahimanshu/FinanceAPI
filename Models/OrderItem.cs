namespace FinanceAPI.Models;

/// <summary>
/// Represents a single security within an order.
/// Example: if you place one order to buy 10 AAPL and 5 MSFT, that's 2 OrderItems.
/// </summary>
public class OrderItem
{
    public int Id { get; set; }
    
    /// <summary>
    /// Foreign key to parent Order
    /// </summary>
    public int OrderId { get; set; }
    
    /// <summary>
    /// Security symbol (e.g., "AAPL", "MSFT")
    /// </summary>
    public string SecuritySymbol { get; set; } = string.Empty;
    
    /// <summary>
    /// Number of shares to buy/sell
    /// </summary>
    public decimal Quantity { get; set; }
    
    /// <summary>
    /// Price per share at time of order
    /// </summary>
    public decimal PricePerShare { get; set; }
    
    /// <summary>
    /// Total for this item = Quantity * PricePerShare
    /// </summary>
    public decimal ItemTotal { get; set; }
}
