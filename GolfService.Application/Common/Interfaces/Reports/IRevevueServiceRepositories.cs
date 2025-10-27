using GolfService.Application.Common.Dtos.Reports.ReportRevenueService;

namespace GolfService.Application.Common.Interfaces.Reports;
public interface IRevenueServiceRepositories
{
    Task<CustomReportResponse<List<ReportRevenueServiceResponse>>> ReportRevenueServiceRepositoriesAsync(
             int year, int by_month_or_precious, CancellationToken cancellationToken);
    Task<CustomReturnDataExcel<List<ReportRevenueServiceResponse>>> ExportReportRevenueServiceAsync(
        string topic,
        int year,
        int by_month_or_precious,
        CancellationToken cancellationToken
        );
}
