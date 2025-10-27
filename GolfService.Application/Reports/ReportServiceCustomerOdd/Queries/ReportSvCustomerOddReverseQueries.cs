
using GolfService.Application.Common.Dtos.Reports.ReportRevenueService;
using GolfService.Application.Common.Dtos.Reports.ReportServiceCustomerOdd;
using GolfService.Application.Common.Interfaces.Reports;
using MediatR;

namespace GolfService.Application.Reports.ReportServiceCustomerOdd.Queries;
public class ReportSvCustomerOddReverseQueries : IRequest<CustomReportResponse<List<ReportServiceCustomerOddReverseDto>>>
{
    public string by_month_or_precious { get; set; } // 2025-07 or 2025-Q1
}

public class ReportSvCustomerOddReverseQueriesHandler : IRequestHandler<ReportSvCustomerOddReverseQueries, CustomReportResponse<List<ReportServiceCustomerOddReverseDto>>>
{
    private readonly IReportServiceCustomerOddRepositories _reportServiceCustomerOddRepositories;
    public ReportSvCustomerOddReverseQueriesHandler(IReportServiceCustomerOddRepositories reportServiceCustomerOddRepositories)
    {
        _reportServiceCustomerOddRepositories = reportServiceCustomerOddRepositories;
    }
    public async Task<CustomReportResponse<List<ReportServiceCustomerOddReverseDto>>> Handle(ReportSvCustomerOddReverseQueries request, CancellationToken cancellationToken)
    {
        return await _reportServiceCustomerOddRepositories.GetReportServiceCustomerOddReverseAsync(request.by_month_or_precious, cancellationToken);
    }
}
