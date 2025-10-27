
using GolfService.Application.Common.Dtos.Reports.ReportEfficiencyLessonEachHlv;
using GolfService.Application.Common.Interfaces.Reports;
using GolfService.Share.Handler;
using MediatR;

namespace GolfService.Application.Reports.ReportEfficiencyLessonEachHlv.Queries;
public class ReportEfficiencyLessonEachHlvQueries : IRequest<MethodCommon.ResponseData<List<ReportEfficiencyLessonEachHlvDtos>>>
{
    public int year { get; set; }
    public int by_month_or_precious { get; set; }
    public List<int>? employeee_ids { get; set; }
    public int page { get; set; }
    public int page_limit { get; set; }
}

public class ReportEfficiencyLessonEachHlvQueriesHandler : IRequestHandler<ReportEfficiencyLessonEachHlvQueries, MethodCommon.ResponseData<List<ReportEfficiencyLessonEachHlvDtos>>>
{
    private readonly IReportEfficiencyLessonEachHlvRepositories _reportEfficiencyLessonEachHlvRepositories;
    public ReportEfficiencyLessonEachHlvQueriesHandler(IReportEfficiencyLessonEachHlvRepositories reportEfficiencyLessonEachHlvRepositories)
    {
        _reportEfficiencyLessonEachHlvRepositories = reportEfficiencyLessonEachHlvRepositories;
    }
    public async Task<MethodCommon.ResponseData<List<ReportEfficiencyLessonEachHlvDtos>>> Handle(ReportEfficiencyLessonEachHlvQueries request, CancellationToken cancellationToken)
    {
        return await _reportEfficiencyLessonEachHlvRepositories.ReportEfficiencyLessonEachHlv(
            request.year,
            request.by_month_or_precious,
            request.employeee_ids,
            request.page,
            request.page_limit,
            cancellationToken);
    }
}
