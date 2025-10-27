using GolfService.Application.Common.Dtos.Reports.ReportRevenueFromHlv;
using GolfService.Application.Common.Dtos.Reports.ReportRevenueService;
using GolfService.Application.Common.Interfaces.Reports;
using MediatR;

namespace GolfService.Application.Reports.ReportRevenueFromHlvBySbdd;
public class ReportRevenueFromHlvReverseQueries : IRequest<CustomReportResponse<List<ReportRevenueFromHlvBySdddReverseDtos>>>
{
    public string by_month_or_quarter { get; set; } /* 2025-07 or 2025-Q1 */
    public int id_hlv { get; set; } /* Mã HLV để lọc */
}

public class ReportRevenueFromHlvReverseHandler : IRequestHandler<ReportRevenueFromHlvReverseQueries, CustomReportResponse<List<ReportRevenueFromHlvBySdddReverseDtos>>>
{
    private readonly IReportRevenueFromHlvRepositories _reportRevenueFromHlvRepositories;
    public ReportRevenueFromHlvReverseHandler(IReportRevenueFromHlvRepositories reportRevenueFromHlvRepositories)
    {
        _reportRevenueFromHlvRepositories = reportRevenueFromHlvRepositories;
    }
    public async Task<CustomReportResponse<List<ReportRevenueFromHlvBySdddReverseDtos>>> Handle(ReportRevenueFromHlvReverseQueries request, CancellationToken cancellationToken)
    {
        return await _reportRevenueFromHlvRepositories.ReportRevenueFromHlvBySdddReverseAsync(
            request.by_month_or_quarter,
            request.id_hlv,
            cancellationToken);
    }
}
