using GolfService.Application.Common.Dtos.Kpi.RequestDto;
using GolfService.Application.Common.Dtos.Kpi.ResponseDto;
using GolfService.Application.Common.Interfaces.Kpi;
using GolfService.Application.Common.Dtos.Reports.ReportRevenueService;
using GolfService.Share.SeeWork;
using MediatR;

namespace GolfService.Application.Kpi.Queries;

public class KpiTeachingSessionsDetailExportExcelQuery : IRequest<CustomReturnDataExcel<List<KpiTeachingSessionDetailItemDto>>>
{
    public required KpiTeachingSessionsDetailRequestDto KpiTeachingSessionsDetailRequestDto { get; set; }
    public CancellationToken CancellationToken { get; set; }
}

public class KpiTeachingSessionsDetailExportExcelQueryHandler : IRequestHandler<KpiTeachingSessionsDetailExportExcelQuery, CustomReturnDataExcel<List<KpiTeachingSessionDetailItemDto>>>
{
    private readonly IKpiRepositories _kpiRepositories;

    public KpiTeachingSessionsDetailExportExcelQueryHandler(IKpiRepositories kpiRepositories)
    {
        _kpiRepositories = kpiRepositories;
    }

    public async Task<CustomReturnDataExcel<List<KpiTeachingSessionDetailItemDto>>> Handle(KpiTeachingSessionsDetailExportExcelQuery request, CancellationToken cancellationToken)
    {
        return await _kpiRepositories.ExportKpiTeachingSessionsDetailAsync(request.KpiTeachingSessionsDetailRequestDto, cancellationToken);
    }
}