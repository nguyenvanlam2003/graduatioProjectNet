using GolfService.Application.Common.Dtos.Kpi.RequestDto;
using GolfService.Application.Common.Dtos.Kpi.ResponseDto;
using GolfService.Application.Common.Interfaces.Kpi;
using GolfService.Application.Common.Dtos.Reports.ReportRevenueService;
using GolfService.Share.SeeWork;
using MediatR;

namespace GolfService.Application.Kpi.Queries;

public class KpiContractsDetailExportExcelQuery : IRequest<CustomReturnDataExcel<List<KpiContractDetailItemDto>>>
{
    public required KpiContractsDetailRequestDto KpiContractsDetailRequestDto { get; set; }
    public CancellationToken CancellationToken { get; set; }
}

public class KpiContractsDetailExportExcelQueryHandler : IRequestHandler<KpiContractsDetailExportExcelQuery, CustomReturnDataExcel<List<KpiContractDetailItemDto>>>
{
    private readonly IKpiRepositories _kpiRepositories;

    public KpiContractsDetailExportExcelQueryHandler(IKpiRepositories kpiRepositories)
    {
        _kpiRepositories = kpiRepositories;
    }

    public async Task<CustomReturnDataExcel<List<KpiContractDetailItemDto>>> Handle(KpiContractsDetailExportExcelQuery request, CancellationToken cancellationToken)
    {
        return await _kpiRepositories.ExportKpiContractsDetailAsync(request.KpiContractsDetailRequestDto, cancellationToken);
    }
}