using GolfService.Application.Common.Dtos.Reports.ReportNumberMemberBuyCourse;
using GolfService.Application.Common.Interfaces.Reports;
using GolfService.Share.Handler;
using MediatR;

namespace GolfService.Application.Reports.ReportNumberMemberBuyCourse;
public class ReportNumberMemberBuyCourseReverseQueries : IRequest<MethodCommon.ResponseData<List<BothReportNumberMemberBuyCourseReverseDtos>>>
{
    public int action { get; set; } // 1 là member mua khoá học, 2 là học viên trở thành member
    public string? by_month { get; set; }
    public int page { get; set; }
    public int page_limit { get; set; }
}

public class ReportNumberMemberBuyCourseReverseHandler : IRequestHandler<ReportNumberMemberBuyCourseReverseQueries, MethodCommon.ResponseData<List<BothReportNumberMemberBuyCourseReverseDtos>>>
{
    private readonly IReportMemberBuyCourseRepositories _reportMemberBuyCourseRepositories;
    public ReportNumberMemberBuyCourseReverseHandler(IReportMemberBuyCourseRepositories reportMemberBuyCourseRepositories)
    {
        _reportMemberBuyCourseRepositories = reportMemberBuyCourseRepositories;
    }
    public async Task<MethodCommon.ResponseData<List<BothReportNumberMemberBuyCourseReverseDtos>>> Handle(ReportNumberMemberBuyCourseReverseQueries request, CancellationToken cancellationToken)
    {
        return await _reportMemberBuyCourseRepositories.GetListNumberMemberBuyCourseReverse(
            request.action,
            request.by_month,
            request.page,
            request.page_limit,
            cancellationToken);
    }
}
