using MassTransit;
using Microsoft.Extensions.Logging;

namespace GolfService.Api.Services;

public class DeviceService : IDeviceService
{
    private readonly IPublishEndpoint _publishEndpoint;
    private readonly ILogger<DeviceService> _logger;

    public DeviceService(IPublishEndpoint publishEndpoint, ILogger<DeviceService> logger)
    {
        _publishEndpoint = publishEndpoint;
        _logger = logger;
    }

    public async Task PublishAsync<T>(T message, string routingKey)
    {
        if (message == null)
            throw new ArgumentNullException(nameof(message));

        if (string.IsNullOrWhiteSpace(routingKey))
            throw new ArgumentException("Routing key cannot be null or empty.", nameof(routingKey));

        await _publishEndpoint.Publish(message, ctx => ctx.SetRoutingKey(routingKey));
        _logger.LogInformation("Published message with routing key {RoutingKey} and type {Type}", routingKey, typeof(T).Name);
    }
}
