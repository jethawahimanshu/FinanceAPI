using System.ComponentModel.DataAnnotations;

namespace FinanceAPI.Dtos;

/// <summary>
/// DTO for creating a new order.
/// Clients POST this JSON to /api/orders.
/// Includes validation attributes (like JSR-380 @Valid in Spring).
/// </summary>
public class CreateOrderRequest
{
    /// <summary>
    /// Account/Client ID placing the order
    /// </summary>
    [Required(ErrorMessage = "AccountId is required")]
    [Range(1, int.MaxValue, ErrorMessage = "AccountId must be > 0")]
    public int AccountId { get; set; }
    
    /// <summary>
    /// Order type: "Buy" or "Sell"
    /// </summary>
    [Required(ErrorMessage = "OrderType is required")]
    [RegularExpression("^(Buy|Sell)$", ErrorMessage = "OrderType must be 'Buy' or 'Sell'")]
    public string OrderType { get; set; } = string.Empty;
    
    /// <summary>
    /// List of items (securities) in this order
    /// </summary>
    [Required]
    [MinLength(1, ErrorMessage = "Order must have at least 1 item")]
    [MaxLength(10, ErrorMessage = "Order can have at most 10 items")]
    public List<OrderItemDto> Items { get; set; } = new();
}

/// <summary>
/// DTO for a single security item in the order
/// </summary>
public class OrderItemDto
{
    /// <summary>
    /// Stock symbol (e.g., "AAPL", "MSFT")
    /// </summary>
    [Required(ErrorMessage = "SecuritySymbol is required")]
    [StringLength(10, MinimumLength = 1, ErrorMessage = "SecuritySymbol must be 1-10 characters")]
    public string SecuritySymbol { get; set; } = string.Empty;
    
    /// <summary>
    /// Number of shares
    /// </summary>
    [Required]
    [Range(0.01, double.MaxValue, ErrorMessage = "Quantity must be > 0")]
    public decimal Quantity { get; set; }
    
    /// <summary>
    /// Price per share
    /// </summary>
    [Required]
    [Range(0.01, double.MaxValue, ErrorMessage = "PricePerShare must be > 0")]
    public decimal PricePerShare { get; set; }
}
