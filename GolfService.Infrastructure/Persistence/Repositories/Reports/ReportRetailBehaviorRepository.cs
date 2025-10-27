using System.Data;
using Dapper;
using GolfService.Application.Common.Dtos.Reports.ReportRetailBehavior;
using GolfService.Application.Common.Dtos.Reports.ReportRevenueService;
using GolfService.Application.Common.Interfaces.Reports;
using GolfService.Application.Helper.Common;
using GolfService.Share.Handler;

namespace GolfService.Infrastructure.Persistence.Repositories.Reports;

public class ReportRetailBehaviorRepository : IReportRetailBehaviorRepositories
{
    private readonly IDbConnection _dbConnection;
    private readonly TenantProvider _tenantProvider;

    public ReportRetailBehaviorRepository(IDbConnection dbConnection,
        TenantProvider tenantProvider)
    {
        _dbConnection = dbConnection;
        _tenantProvider = tenantProvider;
    }

    public async Task<CustomReportResponse<List<ReportRetailBehaviorDtos>>> GetReportRetailBehaviorAsync(
       int year, int by_month_or_precious, CancellationToken cancellationToken)
    {
        /* check tenant id */
        var tenantId = await _tenantProvider.GetTenantIdAsync(cancellationToken);

        if (by_month_or_precious != 1 && by_month_or_precious != 2)
        {
            throw new BadRequestException("by_month_or_quarter must be either 1 (month) or 2 (quarter).");
        }

        if (year < 1900 || year > DateTime.Now.Year)
        {
            throw new BadRequestException($"Year must be between 1900 and {DateTime.Now.Year}.");
        }

        var currentMonth = DateTime.Now.Month;
        var currentQuarter = (currentMonth - 1) / 3 + 1;
        var startDate = new DateTime(year, 1, 1);
        var endDate = by_month_or_precious == 1
            ? new DateTime(year, currentMonth, DateTime.DaysInMonth(year, currentMonth))
            : new DateTime(year, currentQuarter * 3, DateTime.DaysInMonth(year, currentQuarter * 3));

        var result = new List<ReportRetailBehaviorDtos>();
        string query;

        if (by_month_or_precious == 1) // Monthly report
        {
            query = @"
                WITH monthly_data AS (
                    SELECT
                        DATE_FORMAT(cdc.date_time, '%Y-%m') AS month_and_year,
                        COUNT(cdc.id) AS total_ticket_odd,
                        COUNT(DISTINCT cdc.member_id) AS total_unique_member,
                        COALESCE(COUNT(cdc.id) / COUNT(DISTINCT cdc.member_id), 0) AS average_frequency,
                        (
                            SELECT cdtp_sub.name
                            FROM card_daily_checkin cdc_sub
                            INNER JOIN card_daily_tableprices cdtp_sub ON cdc_sub.card_price_id = cdtp_sub.id
                            WHERE
                                cdc_sub.tenant_id = @TenantId
                                AND DATE_FORMAT(cdc_sub.date_time, '%Y-%m') = DATE_FORMAT(cdc.date_time, '%Y-%m')
                                AND cdc_sub.date_time BETWEEN @StartDate AND @EndDate
                                AND (cdc_sub.order_id IS NULL OR cdc_sub.order_id = 0)
                                AND (cdc_sub.parent_id IS NULL OR cdc_sub.parent_id = 0)
                                AND cdc_sub.member_id IS NOT NULL
                            GROUP BY cdc_sub.card_price_id, cdtp_sub.name
                            ORDER BY COUNT(*) DESC
                            LIMIT 1
                        ) AS favorite_service
                    FROM card_daily_checkin cdc
                    LEFT JOIN card_daily_enroll cde ON cde.id = cdc.card_enroll_id
                    WHERE
                        cdc.tenant_id = @TenantId
                        AND cdc.date_time BETWEEN @StartDate AND @EndDate
                        AND (cdc.order_id IS NULL OR cdc.order_id = 0)
                        AND (cdc.parent_id IS NULL OR cdc.parent_id = 0)
                        AND cdc.member_id IS NOT NULL
                        AND cde.is_daily_ticket = 1
                        AND cde.is_enable = 1
                    GROUP BY DATE_FORMAT(cdc.date_time, '%Y-%m')
                ),
                monthly_checkins AS (
                    SELECT
                        DATE_FORMAT(date_time, '%Y-%m') AS month_and_year,
                        COUNT(DISTINCT member_id) AS total_unique_member_checkin
                    FROM card_daily_checkin
                    WHERE 
                        tenant_id = @TenantId
                        AND is_checkin = 1
                        AND member_id IS NOT NULL
                        AND date_time BETWEEN @StartDate AND @EndDate
                        AND (parent_id IS NULL OR parent_id = 0)
                        AND (order_id IS NULL OR order_id = 0)
                    GROUP BY DATE_FORMAT(date_time, '%Y-%m')
                ),
                repeat_customers AS (
                    SELECT
                        DATE_FORMAT(cdc.date_time, '%Y-%m') AS month_and_year,
                        COUNT(DISTINCT CASE
                            WHEN EXISTS (
                                SELECT 1
                                FROM card_daily_checkin prior_cdc
                                WHERE prior_cdc.member_id = cdc.member_id
                                    AND prior_cdc.tenant_id = @TenantId
                                    AND prior_cdc.is_checkin = 1
                                    AND prior_cdc.date_time < STR_TO_DATE(CONCAT(DATE_FORMAT(cdc.date_time, '%Y-%m'), '-01'), '%Y-%m-%d')
                                    AND (prior_cdc.parent_id IS NULL OR prior_cdc.parent_id = 0)
                                    AND (prior_cdc.order_id IS NULL OR prior_cdc.order_id = 0)
                            ) THEN cdc.member_id
                            ELSE NULL
                        END) AS repeat_count_checkin
                    FROM card_daily_checkin cdc
                    WHERE 
                        cdc.tenant_id = @TenantId
                        AND is_checkin = 1
                        AND member_id IS NOT NULL
                        AND date_time BETWEEN @StartDate AND @EndDate
                        AND (parent_id IS NULL OR parent_id = 0)
                        AND (order_id IS NULL OR order_id = 0)
                    GROUP BY DATE_FORMAT(cdc.date_time, '%Y-%m')
                )
                SELECT
                    md.month_and_year,
                    md.total_ticket_odd,
                    md.total_unique_member,
                    md.average_frequency,
                    md.favorite_service,
                    mc.total_unique_member_checkin,
                    rc.repeat_count_checkin AS repeat_count_member_checkin,
                    COALESCE((rc.repeat_count_checkin / NULLIF(mc.total_unique_member_checkin, 0) * 100), 0) AS ratio_customer_back
                FROM monthly_data md
                LEFT JOIN monthly_checkins mc ON md.month_and_year = mc.month_and_year
                LEFT JOIN repeat_customers rc ON md.month_and_year = rc.month_and_year
                ORDER BY md.month_and_year";
        }
        else
        {
            query = @"
                WITH quarterly_data AS (
                    SELECT
                        CONCAT(YEAR(cdc.date_time), '-Q', QUARTER(cdc.date_time)) AS quarter_and_year,
                        COUNT(cdc.id) AS total_ticket_odd,
                        COUNT(DISTINCT cdc.member_id) AS total_unique_member,
                        COALESCE(COUNT(cdc.id) / COUNT(DISTINCT cdc.member_id), 0) AS average_frequency,
                        (
                            SELECT cdtp_sub.name
                            FROM card_daily_checkin cdc_sub
                            INNER JOIN card_daily_tableprices cdtp_sub ON cdc_sub.card_price_id = cdtp_sub.id
                            WHERE
                                cdc_sub.tenant_id = @TenantId
                                AND QUARTER(cdc_sub.date_time) = QUARTER(cdc.date_time)
                                AND YEAR(cdc_sub.date_time) = YEAR(cdc.date_time)
                                AND cdc_sub.date_time BETWEEN @StartDate AND @EndDate
                                AND (cdc_sub.order_id IS NULL OR cdc_sub.order_id = 0)
                                AND (cdc_sub.parent_id IS NULL OR cdc_sub.parent_id = 0)
                                AND cdc_sub.member_id IS NOT NULL
                            GROUP BY cdc_sub.card_price_id, cdtp_sub.name
                            ORDER BY COUNT(*) DESC
                            LIMIT 1
                        ) AS favorite_service
                    FROM card_daily_checkin cdc
                    LEFT JOIN card_daily_enroll cde ON cde.id = cdc.card_enroll_id
                    WHERE
                        cdc.tenant_id = @TenantId
                        AND cdc.date_time BETWEEN @StartDate AND @EndDate
                        AND (cdc.order_id IS NULL OR cdc.order_id = 0)
                        AND (cdc.parent_id IS NULL OR cdc.parent_id = 0)
                        AND cdc.member_id IS NOT NULL
                        AND cde.is_daily_ticket = 1
                        AND cde.is_enable = 1
                    GROUP BY YEAR(cdc.date_time), QUARTER(cdc.date_time)
                ),
                quarterly_checkins AS (
                    SELECT
                        CONCAT(YEAR(date_time), '-Q', QUARTER(date_time)) AS quarter_and_year,
                        COUNT(DISTINCT member_id) AS total_unique_member_checkin
                    FROM card_daily_checkin
                    WHERE 
                        tenant_id = @TenantId
                        AND is_checkin = 1
                        AND member_id IS NOT NULL
                        AND date_time BETWEEN @StartDate AND @EndDate
                        AND (parent_id IS NULL OR parent_id = 0)
                        AND (order_id IS NULL OR order_id = 0)
                    GROUP BY YEAR(date_time), QUARTER(date_time)
                ),
                repeat_customers_quarterly AS (
                    SELECT
                        CONCAT(YEAR(cdc.date_time), '-Q', QUARTER(cdc.date_time)) AS quarter_and_year,
                        COUNT(DISTINCT CASE
                            WHEN EXISTS (
                                SELECT 1
                                FROM card_daily_checkin prior_cdc
                                WHERE prior_cdc.member_id = cdc.member_id
                                    AND prior_cdc.tenant_id = @TenantId
                                    AND prior_cdc.is_checkin = 1
                                    AND (
                                        YEAR(prior_cdc.date_time) < YEAR(cdc.date_time) OR
                                        (YEAR(prior_cdc.date_time) = YEAR(cdc.date_time) AND QUARTER(prior_cdc.date_time) < QUARTER(cdc.date_time))
                                    )
                                    AND (prior_cdc.parent_id IS NULL OR prior_cdc.parent_id = 0)
                                    AND (prior_cdc.order_id IS NULL OR prior_cdc.order_id = 0)
                            ) THEN cdc.member_id
                            ELSE NULL
                        END) AS repeat_count_checkin
                    FROM card_daily_checkin cdc
                    WHERE 
                        cdc.tenant_id = @TenantId
                        AND is_checkin = 1
                        AND member_id IS NOT NULL
                        AND date_time BETWEEN @StartDate AND @EndDate
                        AND (parent_id IS NULL OR parent_id = 0)
                        AND (order_id IS NULL OR order_id = 0)
                    GROUP BY YEAR(cdc.date_time), QUARTER(cdc.date_time)
                )
                SELECT
                    qd.quarter_and_year AS month_and_year,
                    qd.total_ticket_odd,
                    qd.total_unique_member,
                    qd.average_frequency,
                    qd.favorite_service,
                    qc.total_unique_member_checkin,
                    rcq.repeat_count_checkin AS repeat_count_member_checkin,
                    COALESCE((rcq.repeat_count_checkin / NULLIF(qc.total_unique_member_checkin, 0) * 100), 0) AS retention_rate_percentage
                FROM quarterly_data qd
                LEFT JOIN quarterly_checkins qc ON qd.quarter_and_year = qc.quarter_and_year
                LEFT JOIN repeat_customers_quarterly rcq ON qd.quarter_and_year = rcq.quarter_and_year
                ORDER BY qd.quarter_and_year";
        }

        result = (await _dbConnection.QueryAsync<ReportRetailBehaviorDtos>(
            new CommandDefinition(
                commandText: query,
                parameters: new
                {
                    Year = year,
                    CurrentMonth = currentMonth,
                    StartDate = startDate,
                    EndDate = endDate,
                    TenantId = tenantId
                },
                cancellationToken: cancellationToken
            ))).AsList();

        return new CustomReportResponse<List<ReportRetailBehaviorDtos>>
        {
            status = 200,
            message = "Success",
            data = result
        };
    }

    public async Task<CustomReturnDataExcel<List<ReportRetailBehaviorDtos>>> GetReportRetailBehaviorExportExcelAsync(
       string topic,
      int year, int by_month_or_precious, CancellationToken cancellationToken)
    {
        /* check tenant id */
        var TenantId = await _tenantProvider.GetTenantIdAsync(cancellationToken);
        var tenant_code = await _tenantProvider.ExcuteGetTenantCode(TenantId, cancellationToken);

       

        if (by_month_or_precious != 1 && by_month_or_precious != 2)
        {
            throw new BadRequestException("by_month_or_quarter must be either 1 (month) or 2 (quarter).");
        }

        if (year < 1900 || year > DateTime.Now.Year)
        {
            throw new BadRequestException($"Year must be between 1900 and {DateTime.Now.Year}.");
        }

        var currentMonth = DateTime.Now.Month;
        var currentQuarter = (currentMonth - 1) / 3 + 1;
        var startDate = new DateTime(year, 1, 1);
        var endDate = by_month_or_precious == 1
            ? new DateTime(year, currentMonth, DateTime.DaysInMonth(year, currentMonth))
            : new DateTime(year, currentQuarter * 3, DateTime.DaysInMonth(year, currentQuarter * 3));

        var result = new List<ReportRetailBehaviorDtos>();
        string query;

        if (by_month_or_precious == 1) // Monthly report
        {
            query = @"
                WITH monthly_data AS (
                    SELECT
                        DATE_FORMAT(cdc.date_time, '%Y-%m') AS month_and_year,
                        COUNT(cdc.id) AS total_ticket_odd,
                        COUNT(DISTINCT cdc.member_id) AS total_unique_member,
                        COALESCE(COUNT(cdc.id) / COUNT(DISTINCT cdc.member_id), 0) AS average_frequency,
                        (
                            SELECT cdtp_sub.name
                            FROM card_daily_checkin cdc_sub
                            INNER JOIN card_daily_tableprices cdtp_sub ON cdc_sub.card_price_id = cdtp_sub.id
                            WHERE
                                cdc_sub.tenant_id = @TenantId
                                AND DATE_FORMAT(cdc_sub.date_time, '%Y-%m') = DATE_FORMAT(cdc.date_time, '%Y-%m')
                                AND cdc_sub.date_time BETWEEN @StartDate AND @EndDate
                                AND (cdc_sub.order_id IS NULL OR cdc_sub.order_id = 0)
                                AND (cdc_sub.parent_id IS NULL OR cdc_sub.parent_id = 0)
                                AND cdc_sub.member_id IS NOT NULL
                            GROUP BY cdc_sub.card_price_id, cdtp_sub.name
                            ORDER BY COUNT(*) DESC
                            LIMIT 1
                        ) AS favorite_service
                    FROM card_daily_checkin cdc
                    LEFT JOIN card_daily_enroll cde ON cde.id = cdc.card_enroll_id
                    WHERE
                        cdc.tenant_id = @TenantId
                        AND cdc.date_time BETWEEN @StartDate AND @EndDate
                        AND (cdc.order_id IS NULL OR cdc.order_id = 0)
                        AND (cdc.parent_id IS NULL OR cdc.parent_id = 0)
                        AND cdc.member_id IS NOT NULL
                        AND cde.is_daily_ticket = 1
                        AND cde.is_enable = 1
                    GROUP BY DATE_FORMAT(cdc.date_time, '%Y-%m')
                ),
                monthly_checkins AS (
                    SELECT
                        DATE_FORMAT(date_time, '%Y-%m') AS month_and_year,
                        COUNT(DISTINCT member_id) AS total_unique_member_checkin
                    FROM card_daily_checkin
                    WHERE 
                        tenant_id = @TenantId
                        AND is_checkin = 1
                        AND member_id IS NOT NULL
                        AND date_time BETWEEN @StartDate AND @EndDate
                        AND (parent_id IS NULL OR parent_id = 0)
                        AND (order_id IS NULL OR order_id = 0)
                    GROUP BY DATE_FORMAT(date_time, '%Y-%m')
                ),
                repeat_customers AS (
                    SELECT
                        DATE_FORMAT(cdc.date_time, '%Y-%m') AS month_and_year,
                        COUNT(DISTINCT CASE
                            WHEN EXISTS (
                                SELECT 1
                                FROM card_daily_checkin prior_cdc
                                WHERE prior_cdc.member_id = cdc.member_id
                                    AND prior_cdc.tenant_id = @TenantId
                                    AND prior_cdc.is_checkin = 1
                                    AND prior_cdc.date_time < STR_TO_DATE(CONCAT(DATE_FORMAT(cdc.date_time, '%Y-%m'), '-01'), '%Y-%m-%d')
                                    AND (prior_cdc.parent_id IS NULL OR prior_cdc.parent_id = 0)
                                    AND (prior_cdc.order_id IS NULL OR prior_cdc.order_id = 0)
                            ) THEN cdc.member_id
                            ELSE NULL
                        END) AS repeat_count_checkin
                    FROM card_daily_checkin cdc
                    WHERE 
                        cdc.tenant_id = @TenantId
                        AND is_checkin = 1
                        AND member_id IS NOT NULL
                        AND date_time BETWEEN @StartDate AND @EndDate
                        AND (parent_id IS NULL OR parent_id = 0)
                        AND (order_id IS NULL OR order_id = 0)
                    GROUP BY DATE_FORMAT(cdc.date_time, '%Y-%m')
                )
                SELECT
                    md.month_and_year,
                    md.total_ticket_odd,
                    md.total_unique_member,
                    md.average_frequency,
                    md.favorite_service,
                    mc.total_unique_member_checkin,
                    rc.repeat_count_checkin AS repeat_count_member_checkin,
                    COALESCE((rc.repeat_count_checkin / NULLIF(mc.total_unique_member_checkin, 0) * 100), 0) AS ratio_customer_back
                FROM monthly_data md
                LEFT JOIN monthly_checkins mc ON md.month_and_year = mc.month_and_year
                LEFT JOIN repeat_customers rc ON md.month_and_year = rc.month_and_year
                ORDER BY md.month_and_year";
        }
        else
        {
            query = @"
                WITH quarterly_data AS (
                    SELECT
                        CONCAT(YEAR(cdc.date_time), '-Q', QUARTER(cdc.date_time)) AS quarter_and_year,
                        COUNT(cdc.id) AS total_ticket_odd,
                        COUNT(DISTINCT cdc.member_id) AS total_unique_member,
                        COALESCE(COUNT(cdc.id) / COUNT(DISTINCT cdc.member_id), 0) AS average_frequency,
                        (
                            SELECT cdtp_sub.name
                            FROM card_daily_checkin cdc_sub
                            INNER JOIN card_daily_tableprices cdtp_sub ON cdc_sub.card_price_id = cdtp_sub.id
                            WHERE
                                cdc_sub.tenant_id = @TenantId
                                AND QUARTER(cdc_sub.date_time) = QUARTER(cdc.date_time)
                                AND YEAR(cdc_sub.date_time) = YEAR(cdc.date_time)
                                AND cdc_sub.date_time BETWEEN @StartDate AND @EndDate
                                AND (cdc_sub.order_id IS NULL OR cdc_sub.order_id = 0)
                                AND (cdc_sub.parent_id IS NULL OR cdc_sub.parent_id = 0)
                                AND cdc_sub.member_id IS NOT NULL
                            GROUP BY cdc_sub.card_price_id, cdtp_sub.name
                            ORDER BY COUNT(*) DESC
                            LIMIT 1
                        ) AS favorite_service
                    FROM card_daily_checkin cdc
                    LEFT JOIN card_daily_enroll cde ON cde.id = cdc.card_enroll_id
                    WHERE
                        cdc.tenant_id = @TenantId
                        AND cdc.date_time BETWEEN @StartDate AND @EndDate
                        AND (cdc.order_id IS NULL OR cdc.order_id = 0)
                        AND (cdc.parent_id IS NULL OR cdc.parent_id = 0)
                        AND cdc.member_id IS NOT NULL
                        AND cde.is_daily_ticket = 1
                        AND cde.is_enable = 1
                    GROUP BY YEAR(cdc.date_time), QUARTER(cdc.date_time)
                ),
                quarterly_checkins AS (
                    SELECT
                        CONCAT(YEAR(date_time), '-Q', QUARTER(date_time)) AS quarter_and_year,
                        COUNT(DISTINCT member_id) AS total_unique_member_checkin
                    FROM card_daily_checkin
                    WHERE 
                        tenant_id = @TenantId
                        AND is_checkin = 1
                        AND member_id IS NOT NULL
                        AND date_time BETWEEN @StartDate AND @EndDate
                        AND (parent_id IS NULL OR parent_id = 0)
                        AND (order_id IS NULL OR order_id = 0)
                    GROUP BY YEAR(date_time), QUARTER(date_time)
                ),
                repeat_customers_quarterly AS (
                    SELECT
                        CONCAT(YEAR(cdc.date_time), '-Q', QUARTER(cdc.date_time)) AS quarter_and_year,
                        COUNT(DISTINCT CASE
                            WHEN EXISTS (
                                SELECT 1
                                FROM card_daily_checkin prior_cdc
                                WHERE prior_cdc.member_id = cdc.member_id
                                    AND prior_cdc.tenant_id = @TenantId
                                    AND prior_cdc.is_checkin = 1
                                    AND (
                                        YEAR(prior_cdc.date_time) < YEAR(cdc.date_time) OR
                                        (YEAR(prior_cdc.date_time) = YEAR(cdc.date_time) AND QUARTER(prior_cdc.date_time) < QUARTER(cdc.date_time))
                                    )
                                    AND (prior_cdc.parent_id IS NULL OR prior_cdc.parent_id = 0)
                                    AND (prior_cdc.order_id IS NULL OR prior_cdc.order_id = 0)
                            ) THEN cdc.member_id
                            ELSE NULL
                        END) AS repeat_count_checkin
                    FROM card_daily_checkin cdc
                    WHERE 
                        cdc.tenant_id = @TenantId
                        AND is_checkin = 1
                        AND member_id IS NOT NULL
                        AND date_time BETWEEN @StartDate AND @EndDate
                        AND (parent_id IS NULL OR parent_id = 0)
                        AND (order_id IS NULL OR order_id = 0)
                    GROUP BY YEAR(cdc.date_time), QUARTER(cdc.date_time)
                )
                SELECT
                    qd.quarter_and_year AS month_and_year,
                    qd.total_ticket_odd,
                    qd.total_unique_member,
                    qd.average_frequency,
                    qd.favorite_service,
                    qc.total_unique_member_checkin,
                    rcq.repeat_count_checkin AS repeat_count_member_checkin,
                    COALESCE((rcq.repeat_count_checkin / NULLIF(qc.total_unique_member_checkin, 0) * 100), 0) AS retention_rate_percentage
                FROM quarterly_data qd
                LEFT JOIN quarterly_checkins qc ON qd.quarter_and_year = qc.quarter_and_year
                LEFT JOIN repeat_customers_quarterly rcq ON qd.quarter_and_year = rcq.quarter_and_year
                ORDER BY qd.quarter_and_year";
        }

        result = (await _dbConnection.QueryAsync<ReportRetailBehaviorDtos>(
            new CommandDefinition(
                commandText: query,
                parameters: new
                {
                    Year = year,
                    CurrentMonth = currentMonth,
                    StartDate = startDate,
                    EndDate = endDate,
                    TenantId = TenantId
                },
                cancellationToken: cancellationToken
            ))).AsList();

        var fileName = $"Report_retail_behavior{DateTime.UtcNow.Ticks}.xlsx";
        var filePath = tenant_code + "/excel/exports/" + fileName;

        return new CustomReturnDataExcel<List<ReportRetailBehaviorDtos>>
        {
            config = new Configs
            {
                template_file = "BRD_BA_bao_cao_hanh_vi_khach_le.xlsx",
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
                report_name = "BÁO CÁO HÀNH VI KHÁCH LẺ",
                start_date = startDate.ToString("yyyy-MM-dd"),
                end_date = endDate.ToString("yyyy-MM-dd"),
            },
            data = result
        };
    }
}
