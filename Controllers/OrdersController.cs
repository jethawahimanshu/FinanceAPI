using FinanceAPI.Dtos;
using FinanceAPI.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FinanceAPI.Controllers;

/// <summary>
/// OrdersController: HTTP endpoints for order operations.
/// 
/// Analogous to Spring's @RestController.
/// 
/// Key concepts:
/// - [ApiController] enables model validation + better error formatting
/// - [Route("api/[controller]")] routes to /api/orders
/// - Dependency injection via constructor (like Spring @Autowired)
/// - Methods return IActionResult / ActionResult<T> for typed responses
/// </summary>
[ApiController]
[Route("/api/[controller]")]
[Authorize]
public class OrdersController : ControllerBase
{
    private readonly OrderService _orderService;
    
    /// <summary>
    /// Constructor injection: ASP.NET DI automatically provides OrderService instance.
    /// Similar to Spring @Autowired private OrderService orderService;
    /// </summary>
    public OrdersController(OrderService orderService) => _orderService = orderService;

    /// <summary>
    /// POST /api/orders
    /// Creates a new order.
    /// 
    /// HTTP behavior:
    /// - 201 Created = success (resource created)
    /// - 400 Bad Request = validation failed (automatic via [ApiController])
    /// - 500 Internal Server Error = unhandled exception
    /// 
    /// [FromBody]: instructs ASP.NET to deserialize request JSON body into CreateOrderRequest
    /// Similar to Spring's @RequestBody
    /// </summary>
    [HttpPost]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<OrderResponse>> CreateOrder([FromBody] CreateOrderRequest request)
    {
        try
        {
            // Call service to handle business logic
            var response = await _orderService.CreateOrderAsync(request);
            
            // Return 201 Created with response + Location header
            // CreatedAtAction tells client how to fetch the created resource
            return CreatedAtAction(nameof(GetOrder), new { id = response.Id }, response);
        }
        catch (ArgumentException ex)
        {
            // Validation error → 400 Bad Request
            return BadRequest(new { error = ex.Message });
        }
        catch (Exception ex)
        {
            // Unhandled error → 500 Internal Server Error
            return StatusCode(StatusCodes.Status500InternalServerError, new { error = ex.Message });
        }
    }

    /// <summary>
    /// GET /api/orders/{id}
    /// Fetch a specific order by ID.
    /// 
    /// [FromRoute]: {id} parameter comes from URL
    /// Similar to Spring @PathVariable
    /// </summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<OrderResponse>> GetOrder([FromRoute] int id)
    {
        var order = await _orderService.GetOrderByIdAsync(id);
        
        if (order is null)
            return NotFound(new { error = "Order not found" });
        
        return Ok(order);
    }

    /// <summary>
    /// GET /api/orders?accountId=123
    /// Fetch all orders for a specific account.
    /// 
    /// [FromQuery]: accountId comes from query string (?accountId=...)
    /// Similar to Spring @RequestParam
    /// </summary>
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<ActionResult<List<OrderResponse>>> GetUserOrders([FromQuery] int accountId)
    {
        var orders = await _orderService.GetUserOrdersAsync(accountId);
        return Ok(orders);
    }
}
