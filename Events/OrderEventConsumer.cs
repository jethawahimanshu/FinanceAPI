using System.Text.Json;
using Confluent.Kafka;

namespace FinanceAPI.Events;

public class OrderEventConsumer : BackgroundService
{
    private readonly ILogger<OrderEventConsumer> _logger;
    private readonly IConfiguration _configuration;
    private readonly IServiceScopeFactory _serviceScopeFactory;

    public OrderEventConsumer(
        ILogger<OrderEventConsumer> logger,
        IConfiguration configuration,
        IServiceScopeFactory serviceScopeFactory)
    {
        _logger = logger;
        _configuration = configuration;
        _serviceScopeFactory = serviceScopeFactory;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Order Event Consumer is starting");

        var consumerConfig = new ConsumerConfig
        {
            BootstrapServers = _configuration["Kafka:BootstrapServers"] ?? "localhost:9092",
            GroupId = "finance-api-order-consumer",
            AutoOffsetReset = AutoOffsetReset.Earliest,
            EnableAutoCommit = false,
            StatisticsIntervalMs = 5000
        };

        try
        {
            using var consumer = new ConsumerBuilder<Ignore, string>(consumerConfig)
                .SetErrorHandler((_, e) => _logger.LogError("Kafka consumer error: {reason}", e.Reason))
                .Build();

            consumer.Subscribe("orders");

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    var consumeResult = consumer.Consume(TimeSpan.FromSeconds(10));

                    if (consumeResult == null)
                        continue;

                    _logger.LogInformation(
                        "Received message from topic {topic}: partition={partition}, offset={offset}",
                        consumeResult.Topic, consumeResult.Partition, consumeResult.Offset);

                    await ProcessMessageAsync(consumeResult.Message.Value, stoppingToken);

                    // Commit after successful processing
                    consumer.Commit(consumeResult);
                }
                catch (ConsumeException ex)
                {
                    _logger.LogError(ex, "Kafka consume error");
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error processing consumed message");
                }
            }

            consumer.Close();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error in Order Event Consumer");
        }
    }

    private async Task ProcessMessageAsync(string messageValue, CancellationToken stoppingToken)
    {
        try
        {
            var evt = JsonSerializer.Deserialize<OrderCreatedEvent>(messageValue);

            if (evt == null)
            {
                _logger.LogWarning("Failed to deserialize OrderCreatedEvent");
                return;
            }

            _logger.LogInformation("Processing OrderCreatedEvent: orderId={orderId}, customerId={customerId}, correlationId={correlationId}",
                evt.OrderId, evt.CustomerId, evt.CorrelationId);

            // Example: Send notification, update search index, etc.
            _logger.LogInformation("Would send notification for order {orderId} to customer {customerId}",
                evt.OrderId, evt.CustomerId);

            await Task.Delay(100, stoppingToken); // Simulate async work
        }
        catch (JsonException ex)
        {
            _logger.LogError(ex, "Failed to deserialize event message");
        }
    }
}
