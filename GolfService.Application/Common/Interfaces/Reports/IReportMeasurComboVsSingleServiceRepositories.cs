using GolfService.Application.Common.Dtos.Reports.ReportMeasurComboVsSingleService;
using GolfService.Application.Common.Dtos.Reports.ReportRevenueService;

namespace GolfService.Application.Common.Interfaces.Reports;
public interface IReportMeasurComboVsSingleServiceRepositories
{
    Task<CustomReportResponse<List<ReportMeasurComboVsSingleServiceDtos>>> GetReportMeasurComboVsSingleServiceAsync(
        int year,
        int? by_month_or_precious,
        CancellationToken cancellationToken);

    Task<CustomReturnDataExcel<List<ReportMeasurComboVsSingleServiceDtos>>> GetReportMeasurComboVsSingleServiceExportExcelAsync(
       string topic,
       int year,
       int? by_month_or_precious,
       CancellationToken cancellationToken);
}
