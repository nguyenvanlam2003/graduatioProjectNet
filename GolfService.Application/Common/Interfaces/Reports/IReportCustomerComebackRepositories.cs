using GolfService.Application.Common.Dtos.Reports.ReportCustomerComeback;
using GolfService.Application.Common.Dtos.Reports.ReportRevenueService;

namespace GolfService.Application.Common.Interfaces.Reports;
public interface IReportCustomerComebackRepositories
{
    Task<CustomReportResponse<List<ReportCustomerComebackDtos>>> ReportCustomerCombackAsync(
        int year,
        int by_month_or_precious,
        CancellationToken cancellationToken);

    Task<CustomReturnDataExcel<List<ReportCustomerComebackDtos>>> ReportCustomerCombackExportExcelAsync(
        string topic,
        int year,
        int by_month_or_precious,
        CancellationToken cancellationToken);
}
