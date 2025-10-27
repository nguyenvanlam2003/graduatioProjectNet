using GolfService.Application.Common.Dtos.Kpi.RequestDto;
using GolfService.Application.Common.Dtos.Kpi.ResponseDto;
using GolfService.Application.Common.Interfaces.Kpi;
using GolfService.Application.Common.Dtos.Reports.ReportRevenueService;
using MediatR;

namespace GolfService.Application.Kpi.Queries;

public class KpiTeachingSessionsDetailQuery : IRequest<CustomReportResponse<List<KpiTeachingSessionDetailItemDto>>>
{
    public required KpiTeachingSessionsDetailRequestDto KpiTeachingSessionsDetailRequestDto { get; set; }
    public CancellationToken CancellationToken { get; set; }
}

public class KpiTeachingSessionsDetailQueryHandler : IRequestHandler<KpiTeachingSessionsDetailQuery, CustomReportResponse<List<KpiTeachingSessionDetailItemDto>>>
{
    private readonly IKpiRepositories _kpiRepositories;

    public KpiTeachingSessionsDetailQueryHandler(IKpiRepositories kpiRepositories)
    {
        _kpiRepositories = kpiRepositories;
    }

    public async Task<CustomReportResponse<List<KpiTeachingSessionDetailItemDto>>> Handle(KpiTeachingSessionsDetailQuery request, CancellationToken cancellationToken)
    {
        return await _kpiRepositories.GetKpiTeachingSessionsDetailAsync(request.KpiTeachingSessionsDetailRequestDto, cancellationToken);
    }
}