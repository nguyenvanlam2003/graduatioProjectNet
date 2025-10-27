using AutoMapper;
using MassTransit;
using MediatR;
using Newtonsoft.Json;

namespace GolfService.Api.EventBusConsumer;

public class BaseConsumer<T, K> : IConsumer<T>
        where T : class
        where K : class
{
    private readonly ILogger<BaseConsumer<T, K>> _logger;
    private readonly IMediator _mediator;
    private readonly IMapper _mapper;
    public BaseConsumer(ILogger<BaseConsumer<T, K>> logger, IMediator mediator, IMapper mapper)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _mediator = mediator ?? throw new ArgumentNullException(nameof(mediator));
        _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
    }
    public async Task Consume(ConsumeContext<T> context)
    {
        _logger.LogInformation($"[Consumer] handler {nameof(T)} consumer : {JsonConvert.SerializeObject(context)}");
        try
        {
            var eventMessage = context.Message;
            await Handler(eventMessage);
        }
        catch (Exception e)
        {
            _logger.LogError($"[Consumer] handler {nameof(T)} consumer fail : {e.Message}");
            await Handler(context.Message);
        }
    }

    private async Task Handler(T eventMessage)
    {
        var req = _mapper.Map<K>(eventMessage);
        await _mediator.Send(req);
    }
}
