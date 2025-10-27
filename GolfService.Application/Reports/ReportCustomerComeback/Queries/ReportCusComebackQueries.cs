using GolfService.Application.Common.Dtos.Reports.ReportCustomerComeback;
using GolfService.Application.Common.Dtos.Reports.ReportRevenueService;
using GolfService.Application.Common.Interfaces.Reports;
using MediatR;

namespace GolfService.Application.Reports.ReportCustomerComeback.Queries;
public class ReportCusComebackQueries : IRequest<CustomReportResponse<List<ReportCustomerComebackDtos>>>
{
    public int year { get; set; }
    public int by_month_or_precious { get; set; } // 1 for month, 2 for quarter
   
}

public class ReportCusComebackQueriesHandler : IRequestHandler<ReportCusComebackQueries, CustomReportResponse<List<ReportCustomerComebackDtos>>>
{
    private readonly IReportCustomerComebackRepositories _reportCustomerComebackRepositories;
    public ReportCusComebackQueriesHandler(IReportCustomerComebackRepositories reportCustomerComebackRepositories)
    {
        _reportCustomerComebackRepositories = reportCustomerComebackRepositories;
    }
    public async Task<CustomReportResponse<List<ReportCustomerComebackDtos>>> Handle(ReportCusComebackQueries request, CancellationToken cancellationToken)
    {
        return await _reportCustomerComebackRepositories.ReportCustomerCombackAsync(request.year, request.by_month_or_precious, cancellationToken);
    }
}
