using GolfService.Application.Common.Dtos.Kpi.RequestDto;
using GolfService.Application.Common.Dtos.Kpi.ResponseDto;
using GolfService.Application.Common.Interfaces.Kpi;
using GolfService.Application.Common.Dtos.Reports.ReportRevenueService;
using GolfService.Share.SeeWork;
using MediatR;

namespace GolfService.Application.Kpi.Queries;

public class KpiNewMembersDetailExportExcelQuery : IRequest<CustomReturnDataExcel<List<KpiNewMemberDetailItemDto>>>
{
    public required KpiNewMembersDetailRequestDto KpiNewMembersDetailRequestDto { get; set; }
    public CancellationToken CancellationToken { get; set; }
}

public class KpiNewMembersDetailExportExcelQueryHandler : IRequestHandler<KpiNewMembersDetailExportExcelQuery, CustomReturnDataExcel<List<KpiNewMemberDetailItemDto>>>
{
    private readonly IKpiRepositories _kpiRepositories;

    public KpiNewMembersDetailExportExcelQueryHandler(IKpiRepositories kpiRepositories)
    {
        _kpiRepositories = kpiRepositories;
    }

    public async Task<CustomReturnDataExcel<List<KpiNewMemberDetailItemDto>>> Handle(KpiNewMembersDetailExportExcelQuery request, CancellationToken cancellationToken)
    {
        return await _kpiRepositories.ExportKpiNewMembersDetailAsync(request.KpiNewMembersDetailRequestDto, cancellationToken);
    }
}