using System.Collections.Concurrent;
using System.Text.Json;
using System.Text.Json.Serialization;
using Confluent.Kafka;
using OrderAssistant.Models;

namespace OrderAssistant.Messaging
{
    public sealed class OrderStatusProducer : IDisposable
    {

        private readonly IProducer<string, string> _producer;
        private readonly string _topic;
        private readonly IConfiguration _config;

        public OrderStatusProducer(IConfiguration config)
        {
            _config= config;            

            _topic = config["Kafka:Topic"] ?? throw new InvalidOperationException("Kafka:Topic configuration is missing.");

            _producer = new ProducerBuilder<string, string>(new ProducerConfig
            {
                BootstrapServers = config["Kafka:BootstrapServers"],
                EnableIdempotence = true,
                MessageTimeoutMs = 10000
            }).Build();
        }

        public async Task PublishAsync(OrderStatusChanged evt, CancellationToken ct)
        {
            var message = new Message<string, string>
            {
                Key = evt.OrderId.ToString(),
                Value = JsonSerializer.Serialize(evt)
            };

            await _producer.ProduceAsync(_topic, message, ct);
        }

        /// <summary>
        /// Method to dispose the Producer
        /// </summary>
        public void Dispose()
        {
            _producer.Flush(TimeSpan.FromSeconds(5));
            _producer.Dispose();
        }
    }
}
