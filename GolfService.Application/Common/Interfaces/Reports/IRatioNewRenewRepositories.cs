using GolfService.Application.Common.Dtos.Reports.RatioNewRenew;
using GolfService.Application.Common.Dtos.Reports.ReportRevenueService;

namespace GolfService.Application.Common.Interfaces.Report
{
    public interface IRatioNewRenewRepositories
    {
        Task<CustomReportResponse<List<ReportProportionNewRenewDto>>> GetListNewRenewAsync(
            int year,
            int by_month_or_precious,/* 1: tháng, 2: quý */
            List<int>? employeeIds,
            int? type_package, /*1 new, 2 renew*/
            CancellationToken cancellationToken);
        Task<CustomReturnDataExcel<List<ReportProportionNewRenewDto>>> ReportProportionNewRenewExportExcelAsync(
            string topic,
            int year,
            int by_month_or_precious,/* 1: tháng, 2: quý */
            List<int>? employeeIds,
            int? type_package, /*1 new, 2 renew*/
            CancellationToken cancellationToken);

        Task<CustomReportResponse<List<ReportProportionNewRenewReverseDto>>> ReportProportionReverseAsync(
            int id_hlv,
            string by_month_or_quarter,
            string type_package, /*new, renew*/
            CancellationToken cancellationToken);
        Task<CustomReturnDataExcel<List<ReportProportionNewRenewReverseDto>>> ReportProportionNewRenewReverseExportExcelAsync(
            string topic,
            int id_hlv,
            string by_month_or_quarter,
            string type_package, /*new, renew*/
            CancellationToken cancellationToken);
    }
}
