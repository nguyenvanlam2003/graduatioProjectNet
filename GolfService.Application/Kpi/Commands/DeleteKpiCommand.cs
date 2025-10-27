using GolfService.Application.Common.Interfaces.Kpi;
using GolfService.Application.Common.Dtos.Kpi.ResponseDto;
using MediatR;

namespace GolfService.Application.Kpi.Commands;

public class DeleteKpiCommand : IRequest<DeleteKpiResponseDto>
{
    public required int Id { get; set; }
    public CancellationToken CancellationToken { get; set; }
}

public class DeleteKpiCommandHandler : IRequestHandler<DeleteKpiCommand, DeleteKpiResponseDto>
{
    private readonly IKpiRepositories _kpiRepositories;

    public DeleteKpiCommandHandler(IKpiRepositories kpiRepositories)
    {
        _kpiRepositories = kpiRepositories;
    }

    public async Task<DeleteKpiResponseDto> Handle(DeleteKpiCommand request, CancellationToken cancellationToken)
    {
        return await _kpiRepositories.DeleteKpiAsync(request.Id, cancellationToken);
    }
}