using System.Text.Json;
using Confluent.Kafka;
using Microsoft.EntityFrameworkCore;
using OrderAssistant.Data;
using OrderAssistant.Models;

namespace OrderAssistant.Messaging
{
    public class OrderStatusConsumer : BackgroundService
    {
        private readonly IConfiguration _configuration;
        private readonly IServiceScopeFactory _serviceScopeFactory;
        private readonly ILogger<OrderStatusConsumer> _logger;

        public OrderStatusConsumer(IConfiguration configuration, IServiceScopeFactory serviceScopeFactory, ILogger<OrderStatusConsumer> logger)
        {
            _configuration = configuration;
            _serviceScopeFactory = serviceScopeFactory;
            _logger = logger;
        }

        protected override Task ExecuteAsync(CancellationToken ct) =>
        Task.Run(() => ConsumeLoop(ct), ct);   // Consume() blocking hai


        private async Task ConsumeLoop(CancellationToken ct)
        {
            using var consumer = new ConsumerBuilder<string, string>(new ConsumerConfig
            {
                BootstrapServers = _configuration["Kafka:BootstrapServers"],
                GroupId = "order-assistant",
                AutoOffsetReset = AutoOffsetReset.Earliest,
                EnableAutoCommit = false
            }).Build();

            consumer.Subscribe(_configuration["Kafka:Topic"]);

            while (!ct.IsCancellationRequested)
            {
                ConsumeResult<string, string>? result = null;
                try
                {
                    result = consumer.Consume(ct);
                    var evt = JsonSerializer.Deserialize<OrderStatusChanged>(result.Message.Value)!;

                    using var scope = _serviceScopeFactory.CreateScope();
                    var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

                    await db.Orders
                        .Where(o => o.Id == evt.OrderId &&
                            (evt.Status != "Cancelled" || o.Status == "Pending"))
                        .ExecuteUpdateAsync(s => s.SetProperty(o => o.Status, evt.Status), ct);

                    consumer.Commit(result);
                    _logger.LogInformation("Order {OrderId} -> {Status}", evt.OrderId, evt.Status);
                }
                catch (OperationCanceledException) { break; }
                catch (JsonException ex)
                {
                    _logger.LogError(ex, "Bad message skipped");
                    consumer.Commit(result!);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Processing failed, retrying");
                    if (result is not null) consumer.Seek(result.TopicPartitionOffset);
                    await Task.Delay(3000, ct);
                }
            }

            consumer.Close();
        }
    }
}
