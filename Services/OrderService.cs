using FinanceAPI.Data;
using FinanceAPI.Dtos;
using FinanceAPI.Models;
using FinanceAPI.Events;
using Microsoft.EntityFrameworkCore;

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
    private readonly IKafkaProducer _kafkaProducer;
    private readonly ILogger<OrderService> _logger;
    private readonly IHttpContextAccessor _httpContextAccessor;
    
    public OrderService(
        AppDbContext db,
        IKafkaProducer kafkaProducer,
        ILogger<OrderService> logger,
        IHttpContextAccessor httpContextAccessor)
    {
        _db = db;
        _kafkaProducer = kafkaProducer;
        _logger = logger;
        _httpContextAccessor = httpContextAccessor;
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

        // Publish order created event to Kafka
        // Try to get correlation ID from middleware, fallback to new GUID if not found
        var correlationId = _httpContextAccessor.HttpContext?.Items["CorrelationID"] as string
            ?? Guid.NewGuid().ToString();
        
        var orderEvent = new OrderCreatedEvent
        {
            OrderId = order.Id,
            CustomerId = order.AccountId,
            Total = order.TotalValue,
            CreatedAt = DateTime.UtcNow,
            CorrelationId = correlationId
        };

        try
        {
            await _kafkaProducer.PublishEventAsync(orderEvent, "orders", $"order-{order.Id}");
            _logger.LogInformation("Published OrderCreatedEvent for order {orderId} with correlation {correlationId}",
                order.Id, correlationId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to publish OrderCreatedEvent for order {orderId}", order.Id);
            // Note: we don't re-throw here - order is already saved to DB
            // In production, consider an outbox pattern for guaranteed delivery
        }

        // Map entity → response DTO
        return MapToResponse(order);
    }

    /// <summary>
    /// Fetch order by ID (for GET endpoint later)
    /// AsNoTracking() = read-only, better performance since we don't modify
    /// </summary>
    public async Task<OrderResponse?> GetOrderByIdAsync(int orderId)
    {
        var order = await _db.Orders
            .AsNoTracking()
            .Include(o => o.Items)
            .FirstOrDefaultAsync(o => o.Id == orderId);
        
        return order is null ? null : MapToResponse(order);
    }

    /// <summary>
    /// Fetch all orders for an account (for list endpoint later)
    /// </summary>
    public async Task<List<OrderResponse>> GetUserOrdersAsync(int accountId)
    {
        var orders = await _db.Orders
            .AsNoTracking()
            .Include(o => o.Items)
            .Where(o => o.AccountId == accountId)
            .OrderByDescending(o => o.CreatedAt)
            .ToListAsync();
        
        return orders.Select(MapToResponse).ToList();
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
