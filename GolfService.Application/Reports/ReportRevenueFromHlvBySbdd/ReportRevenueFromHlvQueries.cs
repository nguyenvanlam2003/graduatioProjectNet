using GolfService.Application.Common.Dtos.Reports.ReportRevenueFromHlv;
using GolfService.Application.Common.Dtos.Reports.ReportRevenueService;
using GolfService.Application.Common.Interfaces.Reports;
using MediatR;

namespace GolfService.Application.Reports.ReportRevenueFromHlvBySbdd;
public class ReportRevenueFromHlvQueries : IRequest<CustomReportResponse<List<ReportRevenueFromHvlBySbddDtos>>>
{
    public int year { get; set; }
    public int by_month_or_precious { get; set; } // 1 for month, 2 for quarter
    public int[]? employeeIds { get; set; } // Optional filter by employee IDs
}

public class ReportRevenueFromHlvHandler : IRequestHandler<ReportRevenueFromHlvQueries, CustomReportResponse<List<ReportRevenueFromHvlBySbddDtos>>>
{
    private readonly IReportRevenueFromHlvRepositories _reportRevenueFromHlvRepositories;
    public ReportRevenueFromHlvHandler(IReportRevenueFromHlvRepositories reportRevenueFromHlvRepositories)
    {
        _reportRevenueFromHlvRepositories = reportRevenueFromHlvRepositories;
    }
    public async Task<CustomReportResponse<List<ReportRevenueFromHvlBySbddDtos>>> Handle(ReportRevenueFromHlvQueries request, CancellationToken cancellationToken)
    {
        return await _reportRevenueFromHlvRepositories.ReportRevenueFromHvlBySbddAsync(
            request.year,
            request.by_month_or_precious,
            request.employeeIds,
            cancellationToken);
    }
}
