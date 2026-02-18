namespace FinanceAPI.Events;

public record OrderCreatedEvent
{
    public int OrderId { get; init; }
    public int CustomerId { get; init; }
    public decimal Total { get; init; }
    public DateTime CreatedAt { get; init; }
    public string? CorrelationId { get; init; }
}
