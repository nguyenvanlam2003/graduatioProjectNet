using GolfService.Application.Common.Interfaces.Kpi;
using GolfService.Application.Common.Dtos.Kpi.ResponseDto;
using GolfService.Application.Common.Dtos.Kpi.RequestDto;
using MediatR;

namespace GolfService.Application.Kpi.Queries;

public class GetKpisQuery : IRequest<GetKpisResponseDto>
{
    public required GetKpisRequestDto GetKpisRequestDto { get; set; }
    public CancellationToken CancellationToken { get; set; }
}

public class GetKpisQueryHandler : IRequestHandler<GetKpisQuery, GetKpisResponseDto>
{
    private readonly IKpiRepositories _kpiRepositories;

    public GetKpisQueryHandler(IKpiRepositories kpiRepositories)
    {
        _kpiRepositories = kpiRepositories;
    }

    public async Task<GetKpisResponseDto> Handle(GetKpisQuery request, CancellationToken cancellationToken)
    {
        return await _kpiRepositories.GetKpisAsync(request.GetKpisRequestDto, cancellationToken);
    }
}