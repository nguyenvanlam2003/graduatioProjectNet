using GolfService.Application.Common.Interfaces.Kpi;
using GolfService.Application.Common.Dtos.Kpi.RequestDto;
using GolfService.Application.Common.Dtos.Kpi.ResponseDto;
using MediatR;

namespace GolfService.Application.Kpi.Commands;

public class UpdateKpiCommand : IRequest<UpdateKpiResponseDto>
{
    public required int Id { get; set; }
    public required UpdateKpiRequestDto UpdateKpiRequestDto { get; set; }
    public CancellationToken CancellationToken { get; set; }
}

public class UpdateKpiCommandHandler : IRequestHandler<UpdateKpiCommand, UpdateKpiResponseDto>
{
    private readonly IKpiRepositories _kpiRepositories;

    public UpdateKpiCommandHandler(IKpiRepositories kpiRepositories)
    {
        _kpiRepositories = kpiRepositories;
    }

    public async Task<UpdateKpiResponseDto> Handle(UpdateKpiCommand request, CancellationToken cancellationToken)
    {
        return await _kpiRepositories.UpdateKpiAsync(request.Id, request.UpdateKpiRequestDto, cancellationToken);
    }
}