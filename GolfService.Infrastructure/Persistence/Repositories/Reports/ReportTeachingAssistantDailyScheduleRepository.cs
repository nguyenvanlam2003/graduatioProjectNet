using System;
using System.Data;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Collections.Generic;
using Dapper;
using GolfService.Application.Common.Dtos.Reports.ReportTeachingAssistantDailySchedule;
using GolfService.Application.Common.Dtos.Reports.ReportRevenueService;
using GolfService.Application.Common.Interfaces.Reports;
using GolfService.Application.Helper.Common;
using GolfService.Share.Handler;

namespace GolfService.Infrastructure.Persistence.Repositories.Reports
{
    public class ReportTeachingAssistantDailyScheduleRepository
        : IReportTeachingAssistantDailyScheduleRepositories
    {
        private readonly IDbConnection _db;
        private readonly TenantProvider _tenantProvider;

        public ReportTeachingAssistantDailyScheduleRepository(
            IDbConnection db,
            TenantProvider tenantProvider)
        {
            _db = db;
            _tenantProvider = tenantProvider;
        }

        public async Task<MethodCommon.ResponseData<List<ReportTeachingAssistantDailyScheduleDto>>> GetDailyAsync(
            DateOnly startDate,
            DateOnly endDate,
            List<int>? assistantIds,
            List<int>? coachIds,
            decimal? hoursFrom,
            decimal? hoursTo,
            int page,
            int pageLimit,
            CancellationToken ct)
        {
            var effectiveTenantId = await _tenantProvider.GetTenantIdAsync(ct);

            // Validate
            if (startDate > endDate) throw new BadRequestException("start_date <= end_date");
            if (page <= 0)           throw new BadRequestException("page > 0");
            if (pageLimit <= 0)      throw new BadRequestException("page_limit > 0");
            if (hoursFrom.HasValue && hoursTo.HasValue && hoursFrom > hoursTo)
                throw new BadRequestException("hours_from <= hours_to");

            var limit  = pageLimit;
            var offset = (page - 1) * limit;

            // Shared parameters
            var p = new DynamicParameters();
            p.Add("TenantId",  effectiveTenantId);
            p.Add("StartDate", startDate.ToString("yyyy-MM-dd"));
            p.Add("EndDate",   endDate.ToString("yyyy-MM-dd"));

            // SELECT columns (for data query)
            var selectCols = @"
                SELECT
                    DATE_FORMAT(COALESCE(gd.date_time, gd.time_in), '%Y-%m-%d') AS Date,
                    TRIM(CONCAT(ta.first_name,' ',ta.last_name))                 AS Assistant,
                    TRIM(CONCAT(coach.first_name,' ',coach.last_name))           AS Coach,
                    COALESCE(m.full_name, TRIM(CONCAT(m.first_name,' ',m.last_name))) AS Member,
                    tp.name                                                      AS Package,
                    TIME_FORMAT(gd.time_in,  '%H:%i:%s')                         AS TimeIn,
                    TIME_FORMAT(gd.time_out, '%H:%i:%s')                         AS TimeOut,
                    ROUND(
                        COALESCE(gd.total_hour, TIMESTAMPDIFF(MINUTE, gd.time_in, gd.time_out)/60.0),
                        2
                    ) AS Hours,
                    CASE
                        WHEN LOWER(gd.status) IN ('cancel','canceled','cancelled') THEN 'Cancelled'
                        WHEN gd.time_in IS NULL THEN 'No-show'
                        ELSE 'Completed'
                    END AS Status
            ";

            // FROM + WHERE (shared)
            var fromWhere = new StringBuilder(@"
                FROM gym_daily gd
                LEFT JOIN members     m   ON m.id = gd.member_id   AND m.tenant_id = gd.tenant_id
                LEFT JOIN orders      o   ON o.id = gd.order_id    AND o.tenant_id = gd.tenant_id
                LEFT JOIN tableprices tp  ON tp.id = o.table_price_id
                /* Lấy TA theo order_pts bản ghi mới nhất mỗi order */
                LEFT JOIN (
                    SELECT op1.order_id, op1.employee_id
                    FROM order_pts op1
                    JOIN (
                        SELECT order_id, MAX(id) AS max_id
                        FROM order_pts
                        GROUP BY order_id
                    ) x ON x.order_id = op1.order_id AND x.max_id = op1.id
                ) opta ON opta.order_id = o.id
                LEFT JOIN employees ta    ON ta.id = opta.employee_id   AND ta.tenant_id = gd.tenant_id
                LEFT JOIN employees coach ON coach.id = gd.employee_id  AND coach.tenant_id = gd.tenant_id
                WHERE
                    gd.tenant_id = @TenantId
                    AND DATE(COALESCE(gd.date_time, gd.time_in)) BETWEEN @StartDate AND @EndDate
            ");

            // Dynamic filters (append to fromWhere)
            if (hoursFrom.HasValue)
            {
                fromWhere.Append(@"
                    AND ROUND(
                        COALESCE(gd.total_hour, TIMESTAMPDIFF(MINUTE, gd.time_in, gd.time_out)/60.0),
                        2
                    ) >= @HoursFrom");
                p.Add("HoursFrom", hoursFrom);
            }

            if (hoursTo.HasValue)
            {
                fromWhere.Append(@"
                    AND ROUND(
                        COALESCE(gd.total_hour, TIMESTAMPDIFF(MINUTE, gd.time_in, gd.time_out)/60.0),
                        2
                    ) <= @HoursTo");
                p.Add("HoursTo", hoursTo);
            }

            if (coachIds != null && coachIds.Count > 0)
            {
                fromWhere.Append(" AND coach.id IN @CoachIds");
                p.Add("CoachIds", coachIds);
            }

            if (assistantIds != null && assistantIds.Count > 0)
            {
                fromWhere.Append(" AND ta.id IN @AssistantIds");
                p.Add("AssistantIds", assistantIds);
            }

            // Build data & count SQL
            var dataSql = selectCols + fromWhere.ToString() + @"
                ORDER BY Date, COALESCE(Assistant,''), COALESCE(Coach,''), Member
                LIMIT @Limit OFFSET @Offset;";

            var countSql = "SELECT COUNT(1) " + fromWhere.ToString() + ";";

            p.Add("Limit",  limit);
            p.Add("Offset", offset);

            // Execute
            var data = (await _db.QueryAsync<ReportTeachingAssistantDailyScheduleDto>(
                new CommandDefinition(dataSql, p, cancellationToken: ct)
            )).AsList();

            var total = await _db.ExecuteScalarAsync<int>(
                new CommandDefinition(countSql, p, cancellationToken: ct)
            );

            var totalPages = (int)Math.Ceiling(total / (double)limit);

            // Return ResponseData<T> with pagination meta
            return new MethodCommon.ResponseData<List<ReportTeachingAssistantDailyScheduleDto>>
            {
                meta = new MethodCommon.Meta
                {
                    status_code = 0,
                    message = "Success",
                    pagination = new MethodCommon.PaginatedData(
                        total: total,
                        count: data.Count,
                        per_page: limit,
                        current_page: page,
                        total_pages: totalPages
                    )
                },
                data = data
            };
        }

        public async Task<CustomReturnDataExcel<List<ReportTeachingAssistantDailyScheduleDto>>> ExportDailyAsync(
            string topic,
            DateOnly startDate,
            DateOnly endDate,
            List<int>? assistantIds,
            List<int>? coachIds,
            decimal? hoursFrom,
            decimal? hoursTo,
            CancellationToken ct)
        {
            var tenantId   = await _tenantProvider.GetTenantIdAsync(ct);
            var tenantCode = await _tenantProvider.ExcuteGetTenantCode(tenantId, ct);

            if (startDate > endDate) throw new BadRequestException("start_date must be <= end_date");
            if (hoursFrom.HasValue && hoursTo.HasValue && hoursFrom > hoursTo)
                throw new BadRequestException("hours_from must be <= hours_to");

            var p = new DynamicParameters();
            p.Add("TenantId",  tenantId);
            p.Add("StartDate", startDate.ToString("yyyy-MM-dd"));
            p.Add("EndDate",   endDate.ToString("yyyy-MM-dd"));

            var sb = new StringBuilder(@"
                SELECT
                    DATE_FORMAT(COALESCE(gd.date_time, gd.time_in), '%Y-%m-%d') AS `Date`,
                    TRIM(CONCAT(ta.first_name,' ',ta.last_name))                 AS `Assistant`,
                    TRIM(CONCAT(coach.first_name,' ',coach.last_name))           AS `Coach`,
                    COALESCE(m.full_name, TRIM(CONCAT(m.first_name,' ',m.last_name))) AS `Member`,
                    tp.name                                                      AS `Package`,
                    TIME_FORMAT(gd.time_in,  '%H:%i:%s')                         AS `TimeIn`,
                    TIME_FORMAT(gd.time_out, '%H:%i:%s')                         AS `TimeOut`,
                    ROUND(COALESCE(gd.total_hour, TIMESTAMPDIFF(MINUTE, gd.time_in, gd.time_out)/60.0), 2) AS `Hours`,
                    CASE
                        WHEN LOWER(gd.status) IN ('cancel','canceled','cancelled') THEN 'Cancelled'
                        WHEN gd.time_in IS NULL THEN 'No-show'
                        ELSE 'Completed'
                    END AS `Status`
                FROM gym_daily gd
                LEFT JOIN members     m   ON m.id = gd.member_id   AND m.tenant_id = gd.tenant_id
                LEFT JOIN orders      o   ON o.id = gd.order_id    AND o.tenant_id = gd.tenant_id
                LEFT JOIN tableprices tp  ON tp.id = o.table_price_id
                LEFT JOIN (
                    SELECT op1.order_id, op1.employee_id
                    FROM order_pts op1
                    JOIN (SELECT order_id, MAX(id) AS max_id FROM order_pts GROUP BY order_id) x
                        ON x.order_id = op1.order_id AND x.max_id = op1.id
                ) opta ON opta.order_id = o.id
                LEFT JOIN employees ta    ON ta.id = opta.employee_id   AND ta.tenant_id = gd.tenant_id
                LEFT JOIN employees coach ON coach.id = gd.employee_id  AND coach.tenant_id = gd.tenant_id
                WHERE
                    gd.tenant_id = @TenantId
                    AND DATE(COALESCE(gd.date_time, gd.time_in)) BETWEEN @StartDate AND @EndDate
            ");

            if (hoursFrom.HasValue)
            {
                sb.Append(" AND ROUND(COALESCE(gd.total_hour, TIMESTAMPDIFF(MINUTE, gd.time_in, gd.time_out)/60.0),2) >= @HoursFrom");
                p.Add("HoursFrom", hoursFrom);
            }
            if (hoursTo.HasValue)
            {
                sb.Append(" AND ROUND(COALESCE(gd.total_hour, TIMESTAMPDIFF(MINUTE, gd.time_in, gd.time_out)/60.0),2) <= @HoursTo");
                p.Add("HoursTo", hoursTo);
            }
            if (coachIds != null && coachIds.Count > 0)
            {
                sb.Append(" AND coach.id IN @CoachIds");
                p.Add("CoachIds", coachIds);
            }
            if (assistantIds != null && assistantIds.Count > 0)
            {
                sb.Append(" AND ta.id IN @AssistantIds");
                p.Add("AssistantIds", assistantIds);
            }

            sb.Append(" ORDER BY `Date`, COALESCE(`Assistant`,''), COALESCE(`Coach`,''), `Member`;");

            var data = (await _db.QueryAsync<ReportTeachingAssistantDailyScheduleDto>(
                new CommandDefinition(sb.ToString(), p, cancellationToken: ct)
            )).AsList();

            var fileName = $"TeachingAssistantDailySchedule_{DateTime.UtcNow:yyyyMMddHHmmss}.xlsx";
            var filePath = tenantCode + "/excel/exports/" + fileName;

            return new CustomReturnDataExcel<List<ReportTeachingAssistantDailyScheduleDto>>
            {
                config = new Configs
                {
                    template_file = "BRD_BA_TA_daily_schedule.xlsx",
                    file_name     = fileName,
                    topic         = topic,
                    tenant_code   = tenantCode,
                    template_level= 1.0,
                    file_path     = filePath,
                    dir_template  = "\\/var\\/www\\/nextcrm-worker\\/storage\\/app\\/public\\/excel_templates",
                    dir_tmp       = "\\/var\\/www\\/nextcrm-worker\\/storage\\/app\\/public\\/excel_tmp",
                },
                global_marker = new GlobalMarkerSample
                {
                    report_name = "TEACHING ASSISTANT DAILY SCHEDULE",
                    start_date  = startDate.ToString("yyyy-MM-dd"),
                    end_date    = endDate.ToString("yyyy-MM-dd"),
                },
                data = data
            };
        }
    }
}
