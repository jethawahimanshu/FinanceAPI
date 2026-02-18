using FinanceAPI.Data;
using FinanceAPI.Dtos;
using FinanceAPI.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace FinanceAPI.Services;

/// <summary>
/// OrderService: Handles all order business logic.
/// 
/// Key principle: Controllers handle HTTP concerns; Services handle business rules.
/// This is analogous to Spring Boot @Service / Service layer.
/// 
/// Responsibilities:
/// - Validate input
/// - Calculate totals
/// - Persist to database (with transactions)
/// - Return response DTOs
/// </summary>
public class OrderService
{
    private readonly AppDbContext _db;
    private readonly IMemoryCache _cache;
    
    public OrderService(AppDbContext db, IMemoryCache cache)
    {
        _db = db;
        _cache = cache;
    }

    /// <summary>
    /// Create a new order with validation and transaction handling.
    /// 
    /// Key concepts:
    /// 1. Input validation — check required fields, data types, business rules
    /// 2. Domain model creation — Map DTO → domain entity
    /// 3. Business logic — Calculate totals, apply rules
    /// 4. Persistence — SaveChangesAsync() = commit to DB
    /// 5. Response mapping — Entity → Response DTO
    /// </summary>
    public async Task<OrderResponse> CreateOrderAsync(CreateOrderRequest request)
    {
        // Validate input (also checked by [Required] in DTO, but good for defense-in-depth)
        ValidateCreateOrderRequest(request);

        // Create domain entity from DTO
        var order = new Order
        {
            AccountId = request.AccountId,
            OrderType = request.OrderType,
            Status = "Pending", // Default status
            CreatedAt = DateTime.UtcNow,
            Items = new List<OrderItem>()
        };

        // Process each item
        decimal totalValue = 0;
        foreach (var itemDto in request.Items)
        {
            // Calculate item total
            decimal itemTotal = itemDto.Quantity * itemDto.PricePerShare;
            totalValue += itemTotal;

            // Create OrderItem entity
            var item = new OrderItem
            {
                SecuritySymbol = itemDto.SecuritySymbol.ToUpper(),
                Quantity = itemDto.Quantity,
                PricePerShare = itemDto.PricePerShare,
                ItemTotal = itemTotal
            };

            order.Items.Add(item);
        }

        // Set total order value
        order.TotalValue = totalValue;

        // Save to database
        // AddAsync is for async operations; SaveChangesAsync commits the transaction
        _db.Orders.Add(order);
        await _db.SaveChangesAsync();

        // Map entity → response DTO
        return MapToResponse(order);
    }

    /// <summary>
    /// Fetch order by ID with caching
    /// 
    /// Cache strategy:
    /// 1. Check cache first → return if HIT
    /// 2. Query DB on MISS
    /// 3. Store result in cache for 5 minutes
    /// 4. Return result
    /// 
    /// Benefits:
    /// - Repeated requests for same order don't hit DB
    /// - 5-minute TTL (Time To Live) prevents stale data
    /// - Automatic logging for observability
    /// </summary>
    public async Task<OrderResponse?> GetOrderByIdAsync(int orderId)
    {
        // Generate cache key: "order-123"
        string cacheKey = CacheKeys.GetOrderByIdKey(orderId);
        
        // Step 1: Check cache
        if (_cache.TryGetValue(cacheKey, out var cachedOrder))
        {
            // Cache HIT - return immediately without DB query
            Console.WriteLine($"[CACHE HIT] Order {orderId}");
            return (OrderResponse?)cachedOrder;
        }
        
        // Step 2: Cache MISS - query database
        Console.WriteLine($"[CACHE MISS] Order {orderId} - querying DB");
        
        var order = await _db.Orders
            .AsNoTracking()
            .Include(o => o.Items)
            .FirstOrDefaultAsync(o => o.Id == orderId);
        
        if (order is null)
        {
            return null;  // Not found in DB, don't cache
        }
        
        // Step 3: Convert to response DTO
        var response = MapToResponse(order);
        
        // Step 4: Store in cache with 5-minute expiration
        var cacheOptions = new MemoryCacheEntryOptions()
            .SetAbsoluteExpiration(TimeSpan.FromMinutes(5));  // Expires after 5 min
        
        _cache.Set(cacheKey, response, cacheOptions);
        Console.WriteLine($"[CACHE SET] Order {orderId} cached for 5 minutes");
        
        // Step 5: Return result
        return response;
    }

    /// <summary>
    /// Fetch all orders for an account with caching
    /// 
    /// Cache strategy: (Same as GetOrderByIdAsync)
    /// 1. Check cache first → return if HIT
    /// 2. Query DB on MISS
    /// 3. Store result in cache for 10 minutes
    /// 4. Return result
    /// 
    /// Why 10 minutes vs 5?
    /// - List of orders changes less frequently than individual order details
    /// - Account's order list is stable for longer periods
    /// - Reduces DB queries for list endpoints
    /// </summary>
    public async Task<List<OrderResponse>> GetUserOrdersAsync(int accountId)
    {
        // Generate cache key: "orders-account-456"
        string cacheKey = CacheKeys.GetOrdersByAccountIdKey(accountId);
        
        // Step 1: Check cache
        if (_cache.TryGetValue(cacheKey, out var cachedOrders))
        {
            // Cache HIT - return cached list immediately
            Console.WriteLine($"[CACHE HIT] Orders for account {accountId}");
            return (List<OrderResponse>?)cachedOrders ?? new List<OrderResponse>();
        }
        
        // Step 2: Cache MISS - query database
        Console.WriteLine($"[CACHE MISS] Orders for account {accountId} - querying DB");
        
        var orders = await _db.Orders
            .AsNoTracking()
            .Include(o => o.Items)
            .Where(o => o.AccountId == accountId)
            .OrderByDescending(o => o.CreatedAt)
            .ToListAsync();
        
        // Step 3: Convert to response DTOs
        var responses = orders.Select(MapToResponse).ToList();
        
        // Step 4: Store in cache with 10-minute expiration (longer TTL for lists)
        var cacheOptions = new MemoryCacheEntryOptions()
            .SetAbsoluteExpiration(TimeSpan.FromMinutes(10));  // 10-min TTL for list
        
        _cache.Set(cacheKey, responses, cacheOptions);
        Console.WriteLine($"[CACHE SET] Orders for account {accountId} cached for 10 minutes");
        
        // Step 5: Return result
        return responses;
    }

    // ===================== Helper Methods =====================

    /// <summary>
    /// Validate request according to business rules
    /// Examples:
    /// - OrderType must be "Buy" or "Sell"
    /// - Items must not be empty
    /// - Item quantities/prices must be positive
    /// - Account must exist (for now, we'll skip this; in real app, verify account exists)
    /// </summary>
    private void ValidateCreateOrderRequest(CreateOrderRequest request)
    {
        // Check required fields
        if (string.IsNullOrWhiteSpace(request.OrderType))
            throw new ArgumentException("OrderType is required");

        if (!request.OrderType.Equals("Buy", StringComparison.OrdinalIgnoreCase) &&
            !request.OrderType.Equals("Sell", StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("OrderType must be 'Buy' or 'Sell'");

        if (request.Items == null || request.Items.Count == 0)
            throw new ArgumentException("Order must have at least 1 item");

        // Validate each item
        foreach (var item in request.Items)
        {
            if (string.IsNullOrWhiteSpace(item.SecuritySymbol))
                throw new ArgumentException("SecuritySymbol is required for each item");

            if (item.Quantity <= 0)
                throw new ArgumentException("Quantity must be positive");

            if (item.PricePerShare <= 0)
                throw new ArgumentException("PricePerShare must be positive");
        }
    }

    /// <summary>
    /// Map Order entity → OrderResponse DTO
    /// Separates domain model from API contract
    /// </summary>
    private OrderResponse MapToResponse(Order order)
    {
        return new OrderResponse
        {
            Id = order.Id,
            AccountId = order.AccountId,
            OrderType = order.OrderType,
            Status = order.Status,
            TotalValue = order.TotalValue,
            CreatedAt = order.CreatedAt,
            Items = order.Items.Select(oi => new OrderItemResponse
            {
                Id = oi.Id,
                SecuritySymbol = oi.SecuritySymbol,
                Quantity = oi.Quantity,
                PricePerShare = oi.PricePerShare,
                ItemTotal = oi.ItemTotal
            }).ToList()
        };
    }
}
