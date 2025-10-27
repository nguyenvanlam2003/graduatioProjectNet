using GolfService.Application.Common.Dtos.Reports.ReportRevenueHLV;
using GolfService.Application.Common.Dtos.Reports.ReportRevenueService;
using GolfService.Application.Common.Interfaces.Reports;
using MediatR;

namespace GolfService.Application.Reports.ReportRevenueHlv.Queries;
public class ReportRevenueReverseHlvQueries : IRequest<CustomReportResponse<List<ReportRevenueHlvReverseResponse>>>
{
    public string by_month_or_quarter { get; set; } /* 2025-07 or 2025-Q1 */
    public int id_hlv { get; set; }
}

public class ReportRevenueReverseHlvHanlder : IRequestHandler<ReportRevenueReverseHlvQueries, CustomReportResponse<List<ReportRevenueHlvReverseResponse>>>
{
    private readonly IReportRevenueByHLVRepositories _reportRevenueByHLVRepositories;
    public ReportRevenueReverseHlvHanlder(IReportRevenueByHLVRepositories reportRevenueByHLVRepositories)
    {
        _reportRevenueByHLVRepositories = reportRevenueByHLVRepositories;
    }
    public async Task<CustomReportResponse<List<ReportRevenueHlvReverseResponse>>> Handle(ReportRevenueReverseHlvQueries request, CancellationToken cancellationToken)
    {
        return await _reportRevenueByHLVRepositories.ReportRevenueByHLVReverseRepositoriesAsync(
            request.by_month_or_quarter,
            request.id_hlv,
            cancellationToken);
    }
}
