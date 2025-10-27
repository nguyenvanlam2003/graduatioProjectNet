
using GolfService.Application.Common.Dtos.Reports.ReportNumberMemberBuyCourse;
using GolfService.Application.Common.Dtos.Reports.ReportRevenueService;
using GolfService.Application.Common.Interfaces.Reports;
using MediatR;

namespace GolfService.Application.Reports.ReportNumberMemberBuyCourse;
public class ReportNumberMemberBuyCourseQueries : IRequest<CustomReportResponse<List<ReportNumberMemberBuyCourseDtos>>>
{
    public int year { get; set; }
}

public class ReportNumberMemberBuyCourseHandler : IRequestHandler<ReportNumberMemberBuyCourseQueries, CustomReportResponse<List<ReportNumberMemberBuyCourseDtos>>>
{
    private readonly IReportMemberBuyCourseRepositories _reportMemberBuyCourseRepositories;
    public ReportNumberMemberBuyCourseHandler(IReportMemberBuyCourseRepositories reportMemberBuyCourseRepositories)
    {
        _reportMemberBuyCourseRepositories = reportMemberBuyCourseRepositories;
    }
    public async Task<CustomReportResponse<List<ReportNumberMemberBuyCourseDtos>>> Handle(ReportNumberMemberBuyCourseQueries request, CancellationToken cancellationToken)
    {
        return await _reportMemberBuyCourseRepositories.GetListMemberBuyCourseAsync(request.year, cancellationToken);
    }
}
