using GolfService.Application.Common.Dtos.Reports.ReportRevenueHLV;
using GolfService.Application.Common.Dtos.Reports.ReportRevenueService;

namespace GolfService.Application.Common.Interfaces.Reports;
public interface IReportRevenueByHLVRepositories
{
    Task<CustomReportResponse<List<ReportRevenueHlvResponse>>> ReportRevenueByHLVRepositoriesAsync(
        int year,
        int by_month_or_precious,
        int[]? employeeIds,
        CancellationToken cancellationToken);
    Task<CustomReturnDataExcel<List<ReportRevenueHlvResponse>>> ReportRevenueByHLVExcelAsync(
        string topic,
        int year,
        int by_month_or_precious,
         int[]? employeeIds,
        CancellationToken cancellationToken
    );
    Task<CustomReportResponse<List<ReportRevenueHlvReverseResponse>>> ReportRevenueByHLVReverseRepositoriesAsync(
    string by_month_or_quarter, /* 2025-07 or 2025-Q1 */
    int id_hlv, /* Mã HLV để lọc */
    CancellationToken cancellationToken);

    Task<CustomReturnDataExcel<List<ReportRevenueHlvReverseResponse>>> ReportRevenueByHLVReverseExcelRepositoriesAsync(
       string topic,
       string by_month_or_quarter, /* 2025-07 or 2025-Q1 */
       int id_hlv, /* Mã HLV để lọc */
       CancellationToken cancellationToken);



}
