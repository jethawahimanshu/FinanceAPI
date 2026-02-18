namespace FinanceAPI.Middleware;

/// <summary>
/// Middleware to handle Correlation IDs for distributed tracing.
/// 
/// What it does:
/// 1. Reads "Correlation-ID" header from incoming request (if present)
/// 2. If not present, generates a new GUID
/// 3. Stores in HttpContext.Items for access throughout the request
/// 4. Adds to response headers so client can see it
/// 
/// Why it matters:
/// - Enables end-to-end tracing across services
/// - All logs for a request can be grouped by correlation ID
/// - Makes debugging distributed systems much easier
/// 
/// Example:
/// Request: POST /orders with header "Correlation-ID: abc123"
/// → Middleware finds it, stores in HttpContext
/// → OrderService logs: "[CorrelationID: abc123] Creating order"
/// → Event published with CorrelationId: "abc123"
/// → Consumer receives event with CorrelationId: "abc123"
/// → Response includes header "Correlation-ID: abc123"
/// </summary>
public class CorrelationIdMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<CorrelationIdMiddleware> _logger;
    private const string CorrelationIdHeaderName = "Correlation-ID";
    private const string CorrelationIdContextKey = "CorrelationID";

    public CorrelationIdMiddleware(RequestDelegate next, ILogger<CorrelationIdMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    /// <summary>
    /// Main middleware method - called for every request
    /// </summary>
    public async Task InvokeAsync(HttpContext context)
    {
        // Step 1: Try to read Correlation-ID from request headers
        string correlationId;
        if (context.Request.Headers.TryGetValue(CorrelationIdHeaderName, out var correlationIdHeader))
        {
            // Header exists → use it (from upstream service or client)
            correlationId = correlationIdHeader.ToString();
            _logger.LogInformation("Using existing Correlation-ID from request header: {correlationId}", correlationId);
        }
        else
        {
            // Header doesn't exist → generate new GUID
            correlationId = Guid.NewGuid().ToString();
            _logger.LogInformation("Generated new Correlation-ID: {correlationId}", correlationId);
        }

        // Step 2: Store in HttpContext.Items (accessible throughout this request)
        context.Items[CorrelationIdContextKey] = correlationId;

        // Step 3: Add to response headers (so client/downstream can use it)
        context.Response.OnStarting(() =>
        {
            context.Response.Headers[CorrelationIdHeaderName] = correlationId;
            return Task.CompletedTask;
        });

        // Step 4: Call next middleware in pipeline
        try
        {
            await _next(context);
        }
        finally
        {
            _logger.LogInformation("Request completed with Correlation-ID: {correlationId}", correlationId);
        }
    }
}

/// <summary>
/// Helper extension method to easily add middleware to pipeline
/// Usage in Program.cs: app.UseCorrelationId();
/// </summary>
public static class CorrelationIdMiddlewareExtensions
{
    public static IApplicationBuilder UseCorrelationId(this IApplicationBuilder builder)
    {
        return builder.UseMiddleware<CorrelationIdMiddleware>();
    }
}
