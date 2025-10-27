using System.Collections.Generic;
using System.Security.AccessControl;
using System.Threading.Tasks;
using GolfService.Application.Common.Dtos.Reports.ReportRevenueFromHlv;
using GolfService.Application.Common.Dtos.Reports.ReportRevenueService;
using MassTransit;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace GolfService.Application.Common.Interfaces.Reports;
public interface IReportRevenueFromHlvRepositories
{
    Task<CustomReportResponse<List<ReportRevenueFromHvlBySbddDtos>>> ReportRevenueFromHvlBySbddAsync(
     int year,
     int by_month_or_precious,
     int[]? employeeIds,
     CancellationToken cancellationToken);

    Task<CustomReturnDataExcel<List<ReportRevenueFromHvlBySbddDtos>>> ExportReportRevenueFromHvlBySbddAsync(
        string topic,
        int year,
        int by_month_or_precious,
        int[]? employeeIds,
        CancellationToken cancellationToken);

    Task<CustomReportResponse<List<ReportRevenueFromHlvBySdddReverseDtos>>> ReportRevenueFromHlvBySdddReverseAsync(
        string by_month_or_quarter, /* 2025-07 or 2025-Q1 */
        int id_hlv, /* Mã HLV để lọc */
        CancellationToken cancellationToken);

    Task<CustomReturnDataExcel<List<ReportRevenueFromHlvBySdddReverseDtos>>> ExportReportRevenueFromHlvBySdddReverseAsync(
        string topic,
        string by_month_or_quarter, /* 2025-07 or 2025-Q1 */
        int id_hlv, /* Mã HLV để lọc */
        CancellationToken cancellationToken);
}
