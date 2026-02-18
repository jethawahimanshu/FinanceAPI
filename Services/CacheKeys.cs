namespace FinanceAPI.Services;

/// <summary>
/// CacheKeys: Centralized cache key definitions
/// 
/// Why this matters:
/// - Prevents typos (order-123 vs order_123)
/// - Single source of truth for key formats
/// - Easy to refactor/rename keys globally
/// - Type-safe (compiler checks if key exists)
/// 
/// Usage:
///   string key = string.Format(CacheKeys.OrderById, 123);  // "order-123"
///   _cache.Set(key, orderData, options);
///   _cache.TryGetValue(CacheKeys.GetOrderByIdKey(123), out var order);
/// </summary>
public static class CacheKeys
{
    /// <summary>
    /// Cache key format for a single order by ID
    /// Example: "order-123", "order-456"
    /// </summary>
    public const string OrderById = "order-{0}";
    
    /// <summary>
    /// Cache key format for all orders under an account (by account ID)
    /// Example: "orders-account-789", "orders-account-456"
    /// </summary>
    public const string OrdersByAccountId = "orders-account-{0}";
    
    /// <summary>
    /// Helper method: Generate actual cache key for a specific order
    /// </summary>
    /// <param name="orderId">The order ID</param>
    /// <returns>Formatted cache key like "order-123"</returns>
    public static string GetOrderByIdKey(int orderId) => string.Format(OrderById, orderId);
    
    /// <summary>
    /// Helper method: Generate actual cache key for orders by account
    /// </summary>
    /// <param name="accountId">The account ID</param>
    /// <returns>Formatted cache key like "orders-account-456"</returns>
    public static string GetOrdersByAccountIdKey(int accountId) => string.Format(OrdersByAccountId, accountId);
}
