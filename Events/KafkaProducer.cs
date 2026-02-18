using System.Text.Json;
using Confluent.Kafka;

namespace FinanceAPI.Events;

public interface IKafkaProducer
{
    Task PublishEventAsync<T>(T eventData, string topic, string? key = null) where T : class;
}

public class KafkaProducer : IKafkaProducer
{
    private readonly ILogger<KafkaProducer> _logger;
    private readonly ProducerConfig _config;

    public KafkaProducer(IConfiguration configuration, ILogger<KafkaProducer> logger)
    {
        _logger = logger;
        _config = new ProducerConfig
        {
            BootstrapServers = configuration["Kafka:BootstrapServers"] ?? "localhost:9092",
            Acks = Acks.Leader,
            CompressionType = CompressionType.Snappy
        };
    }

    public async Task PublishEventAsync<T>(T eventData, string topic, string? key = null) where T : class
    {
        if (eventData == null)
            throw new ArgumentNullException(nameof(eventData));

        try
        {
            using var producer = new ProducerBuilder<string, string>(_config)
                .SetErrorHandler((_, e) => _logger.LogError("Kafka error: {reason}", e.Reason))
                .Build();

            var json = JsonSerializer.Serialize(eventData);
            var message = new Message<string, string>
            {
                Key = key ?? Guid.NewGuid().ToString(),
                Value = json
            };

            var result = await producer.ProduceAsync(topic, message);
            
            _logger.LogInformation(
                "Event published to topic {topic}: partition={partition}, offset={offset}, key={key}",
                topic, result.Partition, result.Offset, result.Key);

            producer.Flush();
        }
        catch (ProduceException<string, string> ex)
        {
            _logger.LogError(ex, "Failed to publish event to topic {topic}", topic);
            throw;
        }
    }
}
