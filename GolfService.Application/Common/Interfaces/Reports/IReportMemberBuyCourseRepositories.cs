using GolfService.Application.Common.Dtos.Reports.ReportNumberMemberBuyCourse;
using GolfService.Application.Common.Dtos.Reports.ReportRevenueService;
using GolfService.Share.Handler;

namespace GolfService.Application.Common.Interfaces.Reports;
public interface IReportMemberBuyCourseRepositories 
{
    Task<CustomReportResponse<List<ReportNumberMemberBuyCourseDtos>>> GetListMemberBuyCourseAsync(
        int year,
        CancellationToken cancellationToken);
    Task<CustomReturnDataExcel<List<ReportNumberMemberBuyCourseDtos>>> GetListMemberBuyCourseAsync(
       string topic,
       int year,
       CancellationToken cancellationToken);
    Task<MethodCommon.ResponseData<List<BothReportNumberMemberBuyCourseReverseDtos>>> GetListNumberMemberBuyCourseReverse(
         int action,
         string? by_month,
         int page,
         int page_limit,
         CancellationToken cancellationToken);
}
