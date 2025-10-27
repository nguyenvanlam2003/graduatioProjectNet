using System.Threading.Tasks;

namespace GolfService.Api.Services;

public interface IDeviceService
{
    Task PublishAsync<T>(T message, string routingKey);
}
