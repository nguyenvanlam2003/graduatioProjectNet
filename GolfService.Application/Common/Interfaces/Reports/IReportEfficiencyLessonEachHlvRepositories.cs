using GolfService.Application.Common.Dtos.Reports.ReportEfficiencyLessonEachHlv;
using GolfService.Application.Common.Dtos.Reports.ReportRevenueService;
using GolfService.Share.Handler;

namespace GolfService.Application.Common.Interfaces.Reports;
public interface IReportEfficiencyLessonEachHlvRepositories
{
    Task<MethodCommon.ResponseData<List<ReportEfficiencyLessonEachHlvDtos>>> ReportEfficiencyLessonEachHlv(
        int year,
        int by_month_or_precious,
        List<int>? employeee_ids,
        int page,
        int page_limit,
        CancellationToken cancellationToken
        );
    Task<CustomReturnDataExcel<List<ReportEfficiencyLessonEachHlvDtos>>> ReportEfficiencyLessonEachHlvExportExcel(
        string topic,
        int year,
        int by_month_or_precious,
        List<int>? employeee_ids,
        CancellationToken cancellationToken
        );
}
