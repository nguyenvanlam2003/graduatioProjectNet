using GolfService.Application.Common.Dtos.Kpi.RequestDto;
using GolfService.Application.Common.Dtos.Kpi.ResponseDto;
using GolfService.Application.Common.Dtos.Reports.ReportRevenueService;
using GolfService.Application.Common.Interfaces.Kpi;
using GolfService.Share.Handler;
using MediatR;

namespace GolfService.Application.Kpi.Queries;

public class KpiReportQuery : IRequest<CustomReportResponse<List<KpiReportItemDto>>>
{
    public required KpiReportRequestDto KpiReportRequestDto { get; set; }
    public CancellationToken CancellationToken { get; set; }
}

public class KpiReportQueryHandler : IRequestHandler<KpiReportQuery, CustomReportResponse<List<KpiReportItemDto>>>
{
    private readonly IKpiRepositories _kpiRepositories;

    public KpiReportQueryHandler(IKpiRepositories kpiRepositories)
    {
        _kpiRepositories = kpiRepositories;
    }

    public async Task<CustomReportResponse<List<KpiReportItemDto>>> Handle(KpiReportQuery request, CancellationToken cancellationToken)
    {
        return await _kpiRepositories.GetKpiReportAsync(request.KpiReportRequestDto, cancellationToken);
    }
}