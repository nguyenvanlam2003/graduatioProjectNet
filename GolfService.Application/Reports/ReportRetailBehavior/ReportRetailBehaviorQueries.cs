using GolfService.Application.Common.Dtos.Reports.ReportRetailBehavior;
using GolfService.Application.Common.Dtos.Reports.ReportRevenueService;
using GolfService.Application.Common.Interfaces.Reports;
using MediatR;

namespace GolfService.Application.Reports.ReportRetailBehavior;
public class ReportRetailBehaviorQueries : IRequest<CustomReportResponse<List<ReportRetailBehaviorDtos>>>
{
    public int year { get; set; }
    public int by_month_or_precious { get; set; } // 1: tháng, 2: quý
}

public class ReportRetailBehaviorQueriesHandler : IRequestHandler<ReportRetailBehaviorQueries, CustomReportResponse<List<ReportRetailBehaviorDtos>>>
{
    private readonly IReportRetailBehaviorRepositories _reportRetailBehaviorRepositories;
    public ReportRetailBehaviorQueriesHandler(IReportRetailBehaviorRepositories reportRetailBehaviorRepositories)
    {
        _reportRetailBehaviorRepositories = reportRetailBehaviorRepositories;
    }
    public async Task<CustomReportResponse<List<ReportRetailBehaviorDtos>>> Handle(ReportRetailBehaviorQueries request, CancellationToken cancellationToken)
    {
        return await _reportRetailBehaviorRepositories.GetReportRetailBehaviorAsync(request.year, request.by_month_or_precious, cancellationToken);
    }
}
