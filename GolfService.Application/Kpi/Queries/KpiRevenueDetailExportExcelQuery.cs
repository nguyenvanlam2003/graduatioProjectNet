using GolfService.Application.Common.Dtos.Kpi.RequestDto;
using GolfService.Application.Common.Dtos.Kpi.ResponseDto;
using GolfService.Application.Common.Interfaces.Kpi;
using GolfService.Application.Common.Dtos.Reports.ReportRevenueService;
using GolfService.Share.SeeWork;
using MediatR;

namespace GolfService.Application.Kpi.Queries;

public class KpiRevenueDetailExportExcelQuery : IRequest<CustomReturnDataExcel<List<KpiRevenueDetailItemDto>>>
{
    public required KpiRevenueDetailRequestDto KpiRevenueDetailRequestDto { get; set; }
    public CancellationToken CancellationToken { get; set; }
}

public class KpiRevenueDetailExportExcelQueryHandler : IRequestHandler<KpiRevenueDetailExportExcelQuery, CustomReturnDataExcel<List<KpiRevenueDetailItemDto>>>
{
    private readonly IKpiRepositories _kpiRepositories;

    public KpiRevenueDetailExportExcelQueryHandler(IKpiRepositories kpiRepositories)
    {
        _kpiRepositories = kpiRepositories;
    }

    public async Task<CustomReturnDataExcel<List<KpiRevenueDetailItemDto>>> Handle(KpiRevenueDetailExportExcelQuery request, CancellationToken cancellationToken)
    {
        return await _kpiRepositories.ExportKpiRevenueDetailAsync(request.KpiRevenueDetailRequestDto, cancellationToken);
    }
}