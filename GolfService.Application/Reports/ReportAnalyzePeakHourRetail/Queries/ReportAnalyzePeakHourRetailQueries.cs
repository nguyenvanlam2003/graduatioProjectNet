using GolfService.Application.Common.Dtos.Reports.ReportAnalyzePeakHourRetail;
using GolfService.Application.Common.Dtos.Reports.ReportRevenueService;
using GolfService.Application.Common.Interfaces.Reports;
using MediatR;

namespace GolfService.Application.Reports.ReportAnalyzePeakHourRetail.Queries;
public class ReportAnalyzePeakHourRetailQueries : IRequest<CustomReportResponse<List<ReportAnalyzePeakHourRetailDtos>>>
{
    public DateTime start_date { get; set; }
    public DateTime end_date { get; set; }
}

public class ReportAnalyzePeakHourRetailHandler : IRequestHandler<ReportAnalyzePeakHourRetailQueries, CustomReportResponse<List<ReportAnalyzePeakHourRetailDtos>>>
{
    private readonly IReportAnalyzePeakHourRetailRepositories _reportAnalyzePeakHourRetailRepositories;
    public ReportAnalyzePeakHourRetailHandler(IReportAnalyzePeakHourRetailRepositories reportAnalyzePeakHourRetailRepositories)
    {
        _reportAnalyzePeakHourRetailRepositories = reportAnalyzePeakHourRetailRepositories;
    }
    public async Task<CustomReportResponse<List<ReportAnalyzePeakHourRetailDtos>>> Handle(ReportAnalyzePeakHourRetailQueries request, CancellationToken cancellationToken)
    {
        return await _reportAnalyzePeakHourRetailRepositories.GetReportAnalyzePeakHourRetailAsync(request.start_date, request.end_date, cancellationToken);
    }
}
