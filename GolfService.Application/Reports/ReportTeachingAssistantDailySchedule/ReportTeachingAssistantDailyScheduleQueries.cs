using System;
using MediatR;
using System.Collections.Generic;
using GolfService.Share.Handler;
using GolfService.Application.Common.Interfaces.Reports;
using GolfService.Application.Common.Dtos.Reports.ReportTeachingAssistantDailySchedule;
using MassTransit;
using GolfService.Application.Helper.Common;
using GolfService.Share.MessageContract;
using GolfService.Application.Common.Dtos.Reports.ReportRevenueService;

namespace GolfService.Application.Reports.ReportTeachingAssistantDailySchedule
{
    /// <summary>
    /// Query: Báo cáo chi tiết lịch học Trợ giảng (Teaching Assistant) theo ngày.
    /// </summary>
    public class ReportTeachingAssistantDailyScheduleQueries: IRequest<MethodCommon.ResponseData<List<ReportTeachingAssistantDailyScheduleDto>>>
    {
        // Giữ tham số tenant_id để tương thích Controller; Repo sẽ lấy tenant thực từ TenantProvider.
        public int tenant_id { get; set; }

        public DateOnly start_date { get; set; }
        public DateOnly end_date { get; set; }

        /// <summary>Danh sách ID Trợ giảng (Teaching Assistant)</summary>
        public List<int>? assistant_ids { get; set; }

        /// <summary>Danh sách ID HLV (Coach)</summary>
        public List<int>? coach_ids { get; set; }

        /// <summary>Lọc theo khoảng số giờ: từ</summary>
        public decimal? hours_from { get; set; }

        /// <summary>Lọc theo khoảng số giờ: đến</summary>
        public decimal? hours_to { get; set; }

        public int page { get; set; } = 1;
        public int page_limit { get; set; } = 200;
    }

    public class ReportTeachingAssistantDailyScheduleQueriesHandler
        : IRequestHandler<ReportTeachingAssistantDailyScheduleQueries, MethodCommon.ResponseData<List<ReportTeachingAssistantDailyScheduleDto>>>
    {
        private readonly IReportTeachingAssistantDailyScheduleRepositories _repo;

        public ReportTeachingAssistantDailyScheduleQueriesHandler(
            IReportTeachingAssistantDailyScheduleRepositories repo)
        {
            _repo = repo;
        }

        public async Task<MethodCommon.ResponseData<List<ReportTeachingAssistantDailyScheduleDto>>> Handle(
            ReportTeachingAssistantDailyScheduleQueries q,
            CancellationToken ct)
        {
            // --- Validate cơ bản (đồng bộ style các report khác) ---
            if (q.start_date > q.end_date)
                throw new BadRequestException("start_date <= end_date");

            if (q.page <= 0)
                throw new BadRequestException("page > 0");

            if (q.page_limit <= 0)
                throw new BadRequestException("page_limit > 0");

            if (q.hours_from.HasValue && q.hours_to.HasValue && q.hours_from > q.hours_to)
                throw new BadRequestException("hours_from <= hours_to");

            // Gọi repo (repo sẽ dùng TenantProvider để lấy tenant thực, đảm bảo thống nhất dự án)
            return await _repo.GetDailyAsync(
                startDate: q.start_date,
                endDate: q.end_date,
                assistantIds: q.assistant_ids,
                coachIds: q.coach_ids,
                hoursFrom: q.hours_from,
                hoursTo: q.hours_to,
                page: q.page,
                pageLimit: q.page_limit,
                ct: ct
            );
        }
    }
    public class ReportTeachingAssistantDailyScheduleExportExcelQueries 
        : IRequest<CustomReturnDataExcel<List<ReportTeachingAssistantDailyScheduleDto>>>
    {
        public string topic { get; set; } = "";
        public DateOnly start_date { get; set; }
        public DateOnly end_date { get; set; }
        public List<int>? assistant_ids { get; set; }
        public List<int>? coach_ids { get; set; }
        public decimal? hours_from { get; set; }
        public decimal? hours_to { get; set; }
    }

    public class ReportTeachingAssistantDailyScheduleExportExcelHandler 
        : IRequestHandler<ReportTeachingAssistantDailyScheduleExportExcelQueries, CustomReturnDataExcel<List<ReportTeachingAssistantDailyScheduleDto>>>
    {
        private readonly IReportTeachingAssistantDailyScheduleRepositories _repo;
        private readonly TenantProvider _tenantProvider;
        private readonly IBus _bus;
        public ReportTeachingAssistantDailyScheduleExportExcelHandler(
            IReportTeachingAssistantDailyScheduleRepositories repo,
            TenantProvider tenantProvider,
            IBus bus)
        {
            _repo = repo;
            _tenantProvider = tenantProvider;
            _bus = bus;
        }

        public async Task<CustomReturnDataExcel<List<ReportTeachingAssistantDailyScheduleDto>>> Handle(
            ReportTeachingAssistantDailyScheduleExportExcelQueries q,
            CancellationToken ct)
        {
            var result = await _repo.ExportDailyAsync(
                topic: q.topic,
                startDate: q.start_date,
                endDate: q.end_date,
                assistantIds: q.assistant_ids,
                coachIds: q.coach_ids,
                hoursFrom: q.hours_from,
                hoursTo: q.hours_to,
                ct: ct);

            if (result != null)
            {
                var tenantId = await _tenantProvider.GetTenantIdAsync(ct);
                var tenantCode = await _tenantProvider.ExcuteGetTenantCode(tenantId, ct);

                var msg = new ReportTeachingAssistantDailyScheduleMessage
                {
                    topic = q.topic,
                    tenant_code = tenantCode,
                    start_date = q.start_date.ToString("yyyy-MM-dd"),
                    end_date = q.end_date.ToString("yyyy-MM-dd"),
                    assistant_ids = q.assistant_ids?.ToArray(),
                    coach_ids = q.coach_ids?.ToArray(),
                    hours_from = q.hours_from,
                    hours_to = q.hours_to,

                    // DÙNG top-level class
                    config = new ExportConfig
                    {
                        template_file  = result.config.template_file,
                        file_name      = result.config.file_name,
                        topic          = result.config.topic,
                        tenant_code    = result.config.tenant_code,
                        template_level = result.config.template_level ?? 1.0,
                        file_path      = result.config.file_path,
                        dir_template   = result.config.dir_template,
                        dir_tmp        = result.config.dir_tmp
                    },
                    global_marker = new ExportGlobalMarker
                    {
                        report_name = result.global_marker.report_name,
                        start_date  = result.global_marker.start_date,
                        end_date    = result.global_marker.end_date
                    },
                    data = result.data.ConvertAll(d => new ReportTeachingAssistantDailyScheduleMessage.Row
                    {
                        Date = d.Date,
                        Assistant = d.Assistant,
                        Coach = d.Coach,
                        Member = d.Member,
                        Package = d.Package,
                        TimeIn = d.TimeIn,
                        TimeOut = d.TimeOut,
                        Hours = d.Hours,
                        Status = d.Status
                    })
                };
                var sendEndpoint = await _bus.GetSendEndpoint(new Uri("exchange:export_excel_template_worker"));
                await sendEndpoint.Send(msg, ct);
            }

            return result;
        }
    }
}
