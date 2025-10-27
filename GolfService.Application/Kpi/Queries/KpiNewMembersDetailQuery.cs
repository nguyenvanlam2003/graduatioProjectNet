using GolfService.Application.Common.Dtos.Kpi.RequestDto;
using GolfService.Application.Common.Dtos.Kpi.ResponseDto;
using GolfService.Application.Common.Interfaces.Kpi;
using GolfService.Application.Common.Dtos.Reports.ReportRevenueService;
using MediatR;

namespace GolfService.Application.Kpi.Queries;

public class KpiNewMembersDetailQuery : IRequest<CustomReportResponse<List<KpiNewMemberDetailItemDto>>>
{
    public required KpiNewMembersDetailRequestDto KpiNewMembersDetailRequestDto { get; set; }
    public CancellationToken CancellationToken { get; set; }
}

public class KpiNewMembersDetailQueryHandler : IRequestHandler<KpiNewMembersDetailQuery, CustomReportResponse<List<KpiNewMemberDetailItemDto>>>
{
    private readonly IKpiRepositories _kpiRepositories;

    public KpiNewMembersDetailQueryHandler(IKpiRepositories kpiRepositories)
    {
        _kpiRepositories = kpiRepositories;
    }

    public async Task<CustomReportResponse<List<KpiNewMemberDetailItemDto>>> Handle(KpiNewMembersDetailQuery request, CancellationToken cancellationToken)
    {
        return await _kpiRepositories.GetKpiNewMembersDetailAsync(request.KpiNewMembersDetailRequestDto, cancellationToken);
    }
}