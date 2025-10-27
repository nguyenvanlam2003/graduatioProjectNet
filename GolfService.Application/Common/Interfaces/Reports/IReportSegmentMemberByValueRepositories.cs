using GolfService.Application.Common.Dtos.Reports.ReportRevenueService;
using GolfService.Application.Common.Dtos.Reports.ReportSegmentMemberByValue;
using GolfService.Share.Handler;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace GolfService.Application.Common.Interfaces.Reports;
public interface IReportSegmentMemberByValueRepositories
{
    Task<MethodCommon.ResponseData<List<ReportSegmentMemberByValueDtos>>> GetReportSegmentMemberByValueAsync(
        List<int>? member_ids,
        string? member_name,
        decimal? level_spending, /* tổng chi tiếu(total_spending) >= level_spending */
        DateTime start_date,
        DateTime end_date,
        int page,
        int page_limit,
        CancellationToken cancellationToken
    );

    Task<CustomReturnDataExcel<List<ReportSegmentMemberByValueDtos>>> GetReportSegmentMemberByValueExportExcelAsync(
        string topic,
        List<int>? member_ids,
        string? member_name,
        decimal? level_spending, /* tổng chi tiếu(total_spending) >= level_spending */
        DateTime start_date,
        DateTime end_date,
        CancellationToken cancellationToken
    );
}
