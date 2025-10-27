using System.Data;
using Dapper;
using GolfService.Application.Common.Dtos.Reports.ReportAnalyzePeakHourRetail;
using GolfService.Application.Common.Dtos.Reports.ReportRevenueService;
using GolfService.Application.Common.Interfaces.Reports;
using GolfService.Application.Helper.Common;

namespace GolfService.Infrastructure.Persistence.Repositories.Reports;
public class ReportAnalyzePeakHourRetailRepository : IReportAnalyzePeakHourRetailRepositories
{
    private readonly IDbConnection _dbConnection;
    private readonly TenantProvider _tenantProvider;
    public ReportAnalyzePeakHourRetailRepository(IDbConnection dbConnection, TenantProvider tenantProvider)
    {
        _dbConnection = dbConnection;
        _tenantProvider = tenantProvider;
    }

    public async Task<CustomReportResponse<List<ReportAnalyzePeakHourRetailDtos>>> GetReportAnalyzePeakHourRetailAsync(
        DateTime start_date,
        DateTime end_date,
        CancellationToken cancellationToken)
    {
        /* Check tenant ID */
        var tenantId = await _tenantProvider.GetTenantIdAsync(cancellationToken);
        /* Base query parameters */
        var parameters = new
        {
            TenantId = tenantId,
            StartDate = start_date,
            EndDate = end_date,
        };

        /* Build query */
        string query = @"
            WITH time_frames AS (
                SELECT '00:00-02:59' AS time_frame, 0 AS start_hour
                UNION ALL SELECT '03:00-05:59', 3
                UNION ALL SELECT '06:00-08:59', 6
                UNION ALL SELECT '09:00-11:59', 9
                UNION ALL SELECT '12:00-14:59', 12
                UNION ALL SELECT '15:00-17:59', 15
                UNION ALL SELECT '18:00-20:59', 18
                UNION ALL SELECT '21:00-23:59', 21
            )
            SELECT 
                tf.time_frame,
                COALESCE(COUNT(CASE WHEN cdc.is_line = 1 AND cdc.is_checkin = 1 THEN 1 END), 0) AS number_ticket_trackman_range,
                COALESCE(COUNT(CASE WHEN cdc.is_teetime = 1 AND cdc.is_checkin = 1 THEN 1 END), 0) AS number_ticket_teetime,
                COALESCE(COUNT(CASE WHEN (cdc.is_line = 1 OR cdc.is_teetime = 1) AND cdc.is_checkin = 1 THEN 1 END), 0) AS total_number,
                COALESCE(SUM(cdc.final_total), 0) AS revenue
            FROM time_frames tf
            LEFT JOIN card_daily_checkin cdc
                ON CASE 
                       WHEN HOUR(cdc.time_in) BETWEEN 0 AND 2 THEN '00:00-02:59'
                       WHEN HOUR(cdc.time_in) BETWEEN 3 AND 5 THEN '03:00-05:59'
                       WHEN HOUR(cdc.time_in) BETWEEN 6 AND 8 THEN '06:00-08:59'
                       WHEN HOUR(cdc.time_in) BETWEEN 9 AND 11 THEN '09:00-11:59'
                       WHEN HOUR(cdc.time_in) BETWEEN 12 AND 14 THEN '12:00-14:59'
                       WHEN HOUR(cdc.time_in) BETWEEN 15 AND 17 THEN '15:00-17:59'
                       WHEN HOUR(cdc.time_in) BETWEEN 18 AND 20 THEN '18:00-20:59'
                       WHEN HOUR(cdc.time_in) BETWEEN 21 AND 23 THEN '21:00-23:59'
                       ELSE 'Other'
                   END = tf.time_frame
                AND cdc.is_checkin = 1
                AND cdc.parent_id IS NOT NULL
                AND COALESCE(cdc.order_id, 0) = 0
                AND cdc.tenant_id = @TenantId
                AND DATE(cdc.time_in) BETWEEN @StartDate AND @EndDate
            GROUP BY tf.time_frame, tf.start_hour
            ORDER BY tf.start_hour;";

        /* Execute query */
        var result = (await _dbConnection.QueryAsync<ReportAnalyzePeakHourRetailDtos>(
            new CommandDefinition(
                commandText: query,
                parameters: parameters,
                cancellationToken: cancellationToken
            ))).AsList();

        return new CustomReportResponse<List<ReportAnalyzePeakHourRetailDtos>>
        {
            status = 200,
            message = "Get report revenue by HLV successfully",
            data = result
        };
    }

    public async Task<CustomReturnDataExcel<List<ReportAnalyzePeakHourRetailDtos>>> GetReportAnalyzePeakHourRetailExportExcelAsync(
        string topic,
        DateTime start_date,
        DateTime end_date,
        CancellationToken cancellationToken)
    {
        /* Check tenant ID */
        var tenantId = await _tenantProvider.GetTenantIdAsync(cancellationToken);
        var tenant_code = await _tenantProvider.ExcuteGetTenantCode(tenantId, cancellationToken);
        /* Base query parameters */
        var parameters = new
        {
            TenantId = tenantId,
            StartDate = start_date,
            EndDate = end_date,
        };

        /* Build query */
        string query = @"
            WITH time_frames AS (
                SELECT '00:00-02:59' AS time_frame, 0 AS start_hour
                UNION ALL SELECT '03:00-05:59', 3
                UNION ALL SELECT '06:00-08:59', 6
                UNION ALL SELECT '09:00-11:59', 9
                UNION ALL SELECT '12:00-14:59', 12
                UNION ALL SELECT '15:00-17:59', 15
                UNION ALL SELECT '18:00-20:59', 18
                UNION ALL SELECT '21:00-23:59', 21
            )
            SELECT 
                tf.time_frame,
                COALESCE(COUNT(CASE WHEN cdc.is_line = 1 AND cdc.is_checkin = 1 THEN 1 END), 0) AS number_ticket_trackman_range,
                COALESCE(COUNT(CASE WHEN cdc.is_teetime = 1 AND cdc.is_checkin = 1 THEN 1 END), 0) AS number_ticket_teetime,
                COALESCE(COUNT(CASE WHEN (cdc.is_line = 1 OR cdc.is_teetime = 1) AND cdc.is_checkin = 1 THEN 1 END), 0) AS total_number,
                COALESCE(SUM(cdc.final_total), 0) AS revenue
            FROM time_frames tf
            LEFT JOIN card_daily_checkin cdc
                ON CASE 
                       WHEN HOUR(cdc.time_in) BETWEEN 0 AND 2 THEN '00:00-02:59'
                       WHEN HOUR(cdc.time_in) BETWEEN 3 AND 5 THEN '03:00-05:59'
                       WHEN HOUR(cdc.time_in) BETWEEN 6 AND 8 THEN '06:00-08:59'
                       WHEN HOUR(cdc.time_in) BETWEEN 9 AND 11 THEN '09:00-11:59'
                       WHEN HOUR(cdc.time_in) BETWEEN 12 AND 14 THEN '12:00-14:59'
                       WHEN HOUR(cdc.time_in) BETWEEN 15 AND 17 THEN '15:00-17:59'
                       WHEN HOUR(cdc.time_in) BETWEEN 18 AND 20 THEN '18:00-20:59'
                       WHEN HOUR(cdc.time_in) BETWEEN 21 AND 23 THEN '21:00-23:59'
                       ELSE 'Other'
                   END = tf.time_frame
                AND cdc.is_checkin = 1
                AND cdc.parent_id IS NOT NULL
                AND COALESCE(cdc.order_id, 0) = 0
                AND cdc.tenant_id = @TenantId
                AND DATE(cdc.time_in) BETWEEN @StartDate AND @EndDate
            GROUP BY tf.time_frame, tf.start_hour
            ORDER BY tf.start_hour;";

        /* Execute query */
        var result = (await _dbConnection.QueryAsync<ReportAnalyzePeakHourRetailDtos>(
            new CommandDefinition(
                commandText: query,
                parameters: parameters,
                cancellationToken: cancellationToken
            ))).AsList();
        var fileName = $"Report_analyze_peak_hour_retail_{DateTime.UtcNow.Ticks}.xlsx";
        var filePath = tenant_code + "/excel/exports/" + fileName;
        return new CustomReturnDataExcel<List<ReportAnalyzePeakHourRetailDtos>>
        {
            config = new Configs
            {
                template_file = "BRD_BA_bao_cao_phan_bo_gio_cao_diem_khach_le.xlsx",
                file_name = fileName,
                topic = topic,
                tenant_code = tenant_code,
                template_level = 1.0,
                file_path = filePath,
                dir_template = "\\/var\\/www\\/nextcrm-worker\\/storage\\/app\\/public\\/excel_templates",
                dir_tmp = "\\/var\\/www\\/nextcrm-worker\\/storage\\/app\\/public\\/excel_tmp",

            },
            global_marker = new GlobalMarkerSample
            {
                report_name = "BÁO CÁO PHÂN BỔ GIỜ CAO ĐIỂM KHÁCH LẺ",
                start_date = start_date.ToString("yyyy-MM-dd"),
                end_date = end_date.ToString("yyyy-MM-dd"),
            },
            data = result
        };
    }
}
