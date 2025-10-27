using GolfService.Application.Common.Dtos.Kpi.RequestDto;
using GolfService.Application.Common.Dtos.Kpi.ResponseDto;
using GolfService.Application.Common.Interfaces.Kpi;
using GolfService.Application.Common.Dtos.Reports.ReportRevenueService;
using MediatR;

namespace GolfService.Application.Kpi.Queries;

public class KpiContractsDetailQuery : IRequest<CustomReportResponse<List<KpiContractDetailItemDto>>>
{
    public required KpiContractsDetailRequestDto KpiContractsDetailRequestDto { get; set; }
    public CancellationToken CancellationToken { get; set; }
}

public class KpiContractsDetailQueryHandler : IRequestHandler<KpiContractsDetailQuery, CustomReportResponse<List<KpiContractDetailItemDto>>>
{
    private readonly IKpiRepositories _kpiRepositories;

    public KpiContractsDetailQueryHandler(IKpiRepositories kpiRepositories)
    {
        _kpiRepositories = kpiRepositories;
    }

    public async Task<CustomReportResponse<List<KpiContractDetailItemDto>>> Handle(KpiContractsDetailQuery request, CancellationToken cancellationToken)
    {
        return await _kpiRepositories.GetKpiContractsDetailAsync(request.KpiContractsDetailRequestDto, cancellationToken);
    }
}