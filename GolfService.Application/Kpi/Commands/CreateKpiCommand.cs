using GolfService.Application.Common.Interfaces.Kpi;
using GolfService.Application.Common.Dtos.Kpi.RequestDto;
using GolfService.Application.Common.Dtos.Kpi.ResponseDto;
using MediatR;

namespace GolfService.Application.Kpi.Commands;

public class CreateKpiCommand : IRequest<CreateKpiResponseDto>
{
    public required CreateKpiRequestDto CreateKpiRequestDto { get; set; }
    public CancellationToken CancellationToken { get; set; }
}

public class CreateKpiCommandHandler : IRequestHandler<CreateKpiCommand, CreateKpiResponseDto>
{
    private readonly IKpiRepositories _kpiRepositories;

    public CreateKpiCommandHandler(IKpiRepositories kpiRepositories)
    {
        _kpiRepositories = kpiRepositories;
    }

    public async Task<CreateKpiResponseDto> Handle(CreateKpiCommand request, CancellationToken cancellationToken)
    {
        return await _kpiRepositories.CreateKpiAsync(request.CreateKpiRequestDto, cancellationToken);
    }
}