
using GolfService.Application.Common.Dtos.Reports.ReportRevenueService;
using GolfService.Application.Common.Dtos.Reports.ReportServiceCustomerOdd;
using GolfService.Application.Common.Interfaces.Reports;
using MediatR;

namespace GolfService.Application.Reports.ReportServiceCustomerOdd.Queries;
public class ReportSvCustomerOddQueries : IRequest<CustomReportResponse<List<ReportServiceCustomerOddDto>>>
{
    public int year { get; set; }
    public int by_month_or_precious { get; set; }
}

public class ReportSvCustomerOddQueriesHandler : IRequestHandler<ReportSvCustomerOddQueries, CustomReportResponse<List<ReportServiceCustomerOddDto>>>
{
    private readonly IReportServiceCustomerOddRepositories _reportServiceCustomerOddRepositories;
    public ReportSvCustomerOddQueriesHandler(IReportServiceCustomerOddRepositories reportServiceCustomerOddRepositories)
    {
        _reportServiceCustomerOddRepositories = reportServiceCustomerOddRepositories;
    }
    public async Task<CustomReportResponse<List<ReportServiceCustomerOddDto>>> Handle(ReportSvCustomerOddQueries request, CancellationToken cancellationToken)
    {
        return await _reportServiceCustomerOddRepositories.GetReportServiceCustomerOddReverseAsync(request.year, request.by_month_or_precious, cancellationToken);
    }
}
