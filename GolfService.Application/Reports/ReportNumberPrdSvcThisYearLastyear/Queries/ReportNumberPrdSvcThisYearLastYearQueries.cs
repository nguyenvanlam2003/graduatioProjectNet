using GolfService.Application.Common.Dtos.Reports.ReportNumberProductLastYearThisYear;
using GolfService.Application.Common.Interfaces.Reports;
using GolfService.Share.Handler;
using MediatR;

namespace GolfService.Application.Reports.ReportNumberPrdSvcThisYearLastyear.Queries;
public class ReportNumberPrdSvcThisYearLastYearQueries : IRequest<MethodCommon.ResponseData<List<ReportNumberProductLastYearThisYearDtos>>>
{
    public List<int>? type_prd_svc_ids { get; set; }
    public int year { get; set; }
    public int page { get; set; }
    public int page_limit { get; set; }
}

public class ReportNumberPrdSvcThisYearLastYearHandler : IRequestHandler<ReportNumberPrdSvcThisYearLastYearQueries, MethodCommon.ResponseData<List<ReportNumberProductLastYearThisYearDtos>>>
{
    private readonly IReportNumberPrdSvcLastYearThisYearRepositories _reportNumberPrdSvcLastYearThisYearRepositories;
    public ReportNumberPrdSvcThisYearLastYearHandler(IReportNumberPrdSvcLastYearThisYearRepositories reportNumberPrdSvcLastYearThisYearRepositories)
    {
        _reportNumberPrdSvcLastYearThisYearRepositories = reportNumberPrdSvcLastYearThisYearRepositories;
    }
    public async Task<MethodCommon.ResponseData<List<ReportNumberProductLastYearThisYearDtos>>> Handle(ReportNumberPrdSvcThisYearLastYearQueries request, CancellationToken cancellationToken)
    {
        return await _reportNumberPrdSvcLastYearThisYearRepositories.ReportNumberProductLastYearThisYearAsync(
            request.type_prd_svc_ids,
            request.year,
            request.page,
            request.page_limit,
            cancellationToken);
    }
}
