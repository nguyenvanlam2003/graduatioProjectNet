using GolfService.Application.Common.Dtos.Reports.ReportNumberProductLastYearThisYear;
using GolfService.Application.Common.Dtos.Reports.ReportRevenueService;
using GolfService.Share.Handler;

namespace GolfService.Application.Common.Interfaces.Reports;
public interface IReportNumberPrdSvcLastYearThisYearRepositories
{
    Task<MethodCommon.ResponseData<List<ReportNumberProductLastYearThisYearDtos>>> ReportNumberProductLastYearThisYearAsync(
        List<int>? type_prd_svc_ids,
        int year,
        int page,
        int page_limit,
        CancellationToken cancellationToken);
    Task<CustomReturnDataExcel<List<ReportNumberProductLastYearThisYearDtos>>> ReportNumberProductLastYearThisYearExportExcelAsync(
        string topic,
        List<int>? type_prd_svc_ids,
        int year,
        CancellationToken cancellationToken);
}
