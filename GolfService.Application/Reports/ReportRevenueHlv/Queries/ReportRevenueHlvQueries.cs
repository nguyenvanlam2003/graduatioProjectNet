using GolfService.Application.Common.Dtos.Reports.ReportRevenueHLV;
using GolfService.Application.Common.Dtos.Reports.ReportRevenueService;
using GolfService.Application.Common.Interfaces.Reports;
using MediatR;

namespace GolfService.Application.Reports.ReportRevenueHlv.Queries;
public class ReportRevenueHlvQueries : IRequest<CustomReportResponse<List<ReportRevenueHlvResponse>>>
{
    public int year { get; set; }
    public int by_month_or_quarter { get; set; } // 1: by month, 2: by quarter
    public int[]? employeeIds { get; set; } // Optional, can be null
}

public class ReportReveNueHlvHanlder : IRequestHandler<ReportRevenueHlvQueries, CustomReportResponse<List<ReportRevenueHlvResponse>>>
{
    private readonly IReportRevenueByHLVRepositories _reportRevenueByHLVRepositories;
    public ReportReveNueHlvHanlder(IReportRevenueByHLVRepositories reportRevenueByHLVRepositories)
    {
        _reportRevenueByHLVRepositories = reportRevenueByHLVRepositories;
    }
    public async Task<CustomReportResponse<List<ReportRevenueHlvResponse>>> Handle(ReportRevenueHlvQueries request, CancellationToken cancellationToken)
    {
        return await _reportRevenueByHLVRepositories.ReportRevenueByHLVRepositoriesAsync(
            request.year,
            request.by_month_or_quarter,
            request.employeeIds,
            cancellationToken);
    }
}
