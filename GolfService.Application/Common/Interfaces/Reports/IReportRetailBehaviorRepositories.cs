using GolfService.Application.Common.Dtos.Reports.ReportRetailBehavior;
using GolfService.Application.Common.Dtos.Reports.ReportRevenueService;

namespace GolfService.Application.Common.Interfaces.Reports;
public interface IReportRetailBehaviorRepositories
{
    Task<CustomReportResponse<List<ReportRetailBehaviorDtos>>> GetReportRetailBehaviorAsync(
       int year, int by_month_or_precious, CancellationToken cancellationToken);
    Task<CustomReturnDataExcel<List<ReportRetailBehaviorDtos>>> GetReportRetailBehaviorExportExcelAsync(
       string topic,
      int year, int by_month_or_precious, CancellationToken cancellationToken);
}
