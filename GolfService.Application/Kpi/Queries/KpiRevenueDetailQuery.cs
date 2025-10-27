using GolfService.Application.Common.Dtos.Kpi.RequestDto;
using GolfService.Application.Common.Dtos.Kpi.ResponseDto;
using GolfService.Application.Common.Interfaces.Kpi;
using GolfService.Application.Common.Dtos.Reports.ReportRevenueService;
using MediatR;

namespace GolfService.Application.Kpi.Queries;

public class KpiRevenueDetailQuery : IRequest<CustomReportResponse<List<KpiRevenueDetailItemDto>>>
{
    public required KpiRevenueDetailRequestDto KpiRevenueDetailRequestDto { get; set; }
    public CancellationToken CancellationToken { get; set; }
}

public class KpiRevenueDetailQueryHandler : IRequestHandler<KpiRevenueDetailQuery, CustomReportResponse<List<KpiRevenueDetailItemDto>>>
{
    private readonly IKpiRepositories _kpiRepositories;

    public KpiRevenueDetailQueryHandler(IKpiRepositories kpiRepositories)
    {
        _kpiRepositories = kpiRepositories;
    }

    public async Task<CustomReportResponse<List<KpiRevenueDetailItemDto>>> Handle(KpiRevenueDetailQuery request, CancellationToken cancellationToken)
    {
        return await _kpiRepositories.GetKpiRevenueDetailAsync(request.KpiRevenueDetailRequestDto, cancellationToken);
    }
}