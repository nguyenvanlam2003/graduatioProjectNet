using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using GolfService.Application.Common.Dtos.Reports.ReportTeachingAssistantDailySchedule;
using GolfService.Application.Common.Dtos.Reports.ReportRevenueService;
using GolfService.Share.Handler;

namespace GolfService.Application.Common.Interfaces.Reports
{
    public interface IReportTeachingAssistantDailyScheduleRepositories
    {
        // Lấy danh sách + pagination
        Task<MethodCommon.ResponseData<List<ReportTeachingAssistantDailyScheduleDto>>> GetDailyAsync(
            DateOnly startDate,
            DateOnly endDate,
            List<int>? assistantIds,
            List<int>? coachIds,
            decimal? hoursFrom,
            decimal? hoursTo,
            int page,
            int pageLimit,
            CancellationToken ct);

        // Export Excel
        Task<CustomReturnDataExcel<List<ReportTeachingAssistantDailyScheduleDto>>> ExportDailyAsync(
            string topic,
            DateOnly startDate,
            DateOnly endDate,
            List<int>? assistantIds,
            List<int>? coachIds,
            decimal? hoursFrom,
            decimal? hoursTo,
            CancellationToken ct);
    }
}
