using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using RabbitMQ.Client;

namespace GolfService.Application.Helpers.RabbitMq
{
    public class RabbitMqPublisher
    {
        private readonly IConfiguration _configuration;
        private readonly ILogger<RabbitMqPublisher> _logger;

        public RabbitMqPublisher(IConfiguration configuration, ILogger<RabbitMqPublisher> logger)
        {
            _configuration = configuration;
            _logger = logger;
        }

        public async Task PublishToTopicAsync(string body, string routingKey)
        {
            var section = _configuration.GetSection("RabbitMq");
            var factory = new ConnectionFactory
            {
                HostName = section["Host"],
                Port = int.Parse(section["Port"] ?? "5672"),
                UserName = section["Login"],
                Password = section["Password"],
                VirtualHost = section["Vhost"] ?? "/"
            };

            // ✅ API mới: phải dùng async
            await using var connection = await factory.CreateConnectionAsync();
            await using var channel = await connection.CreateChannelAsync();

            // 🔹 Khai báo exchange kiểu "topic"
            await channel.ExchangeDeclareAsync("amq.topic", ExchangeType.Topic, durable: true, autoDelete: false);

            var props = new BasicProperties
            {
                ContentType = "application/json"
            };

            var messageBody = Encoding.UTF8.GetBytes(body);

            // 🔹 Gửi message lên exchange
            await channel.BasicPublishAsync(
                exchange: "amq.topic",
                routingKey: routingKey,
                mandatory: false,
                basicProperties: props,
                body: messageBody
            );

            _logger.LogInformation($"✅ Sent message to amq.topic with routing key '{routingKey}'");
        }
    }
}
