using GolfService.Application.Common.Dtos.Reports.ReportAnalyzePeakHourRetail;
using GolfService.Application.Common.Dtos.Reports.ReportRevenueService;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace GolfService.Application.Common.Interfaces.Reports;
public interface IReportAnalyzePeakHourRetailRepositories
{
    Task<CustomReportResponse<List<ReportAnalyzePeakHourRetailDtos>>> GetReportAnalyzePeakHourRetailAsync(
        DateTime start_date,
        DateTime end_date,
        CancellationToken cancellationToken);

    Task<CustomReturnDataExcel<List<ReportAnalyzePeakHourRetailDtos>>> GetReportAnalyzePeakHourRetailExportExcelAsync(
        string topic,
        DateTime start_date,
        DateTime end_date,
        CancellationToken cancellationToken);
}
