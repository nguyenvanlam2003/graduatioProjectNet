
using GolfService.Application.Common.Dtos.Reports.ReportRevenueService;
using GolfService.Application.Common.Dtos.Reports.ReportServiceCustomerOdd;

namespace GolfService.Application.Common.Interfaces.Reports;
public interface IReportServiceCustomerOddRepositories
{
    Task<CustomReportResponse<List<ReportServiceCustomerOddDto>>> GetReportServiceCustomerOddReverseAsync(
        int year,
        int by_month_or_precious,
        CancellationToken cancellationToken);
    Task<CustomReturnDataExcel<List<ReportServiceCustomerOddDto>>> GetReportServiceCustomerOddReverseExportExcelAsync(
        string topic,
        int year,
        int by_month_or_precious,
        CancellationToken cancellationToken);
    Task<CustomReportResponse<List<ReportServiceCustomerOddReverseDto>>> GetReportServiceCustomerOddReverseAsync(
        string by_month_or_precious, /* 2025-07 or 2025-Q1 */
        CancellationToken cancellationToken);
    Task<CustomReturnDataExcel<List<ReportServiceCustomerOddReverseDto>>> GetReportServiceCustomerOddReverseExportExcelAsync(
        string topic,
        string by_month_or_precious, /* 2025-07 or 2025-Q1 */
        CancellationToken cancellationToken);
}
