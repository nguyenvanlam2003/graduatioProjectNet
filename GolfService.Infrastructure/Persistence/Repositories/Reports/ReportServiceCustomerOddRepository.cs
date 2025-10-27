using System.Data;
using System.Globalization;
using System.Text.RegularExpressions;
using Dapper;
using GolfService.Application.Common.Dtos.Reports.ReportRevenueService;
using GolfService.Application.Common.Dtos.Reports.ReportServiceCustomerOdd;
using GolfService.Application.Common.Interfaces.Reports;
using GolfService.Application.Helper.Common;
using GolfService.Share.Handler;

namespace GolfService.Infrastructure.Persistence.Repositories.Reports;
public class ReportServiceCustomerOddRepository : IReportServiceCustomerOddRepositories
{
    private readonly IDbConnection _dbConnection;
    private readonly TenantProvider _tenantProvider;
    public ReportServiceCustomerOddRepository(IDbConnection dbConnection, TenantProvider tenantProvider)
    {
        _dbConnection = dbConnection ?? throw new ArgumentNullException(nameof(dbConnection));
        _tenantProvider = tenantProvider;
    }

    #region report sv customer odd 
    public async Task<CustomReportResponse<List<ReportServiceCustomerOddDto>>> GetReportServiceCustomerOddReverseAsync(
        int year,
        int by_month_or_precious,
        CancellationToken cancellationToken)
    {
        /* Check tenant id */
        var tenantId = await _tenantProvider.GetTenantIdAsync(cancellationToken);

        if (by_month_or_precious != 1 && by_month_or_precious != 2)
        {
            throw new BadRequestException("by_month_or_quarter must be either 1 or 2.");
        }

        if (year < 1900 || year > DateTime.Now.Year)
        {
            throw new BadRequestException("Invalid year provided.");
        }

        /* Calculate date range */
        var currentMonth = DateTime.Now.Month;
        var currentQuarter = (currentMonth - 1) / 3 + 1;
        var startDate = new DateTime(year, 1, 1);
        var endDate = by_month_or_precious == 1
            ? new DateTime(year, currentMonth, DateTime.DaysInMonth(year, currentMonth))
            : new DateTime(year, currentQuarter * 3, DateTime.DaysInMonth(year, currentQuarter * 3));

        /* Base query parameters */
        var parameters = new
        {
            TenantId = tenantId,
            StartDate = startDate,
            EndDate = endDate,
        };

        string query;

        if (by_month_or_precious == 1)
        {
            query = @"
                WITH MonthlyStats AS (
                    SELECT
                        DATE_FORMAT(cdc.date_time, '%Y-%m') AS month_and_year,
                        COUNT(cdc.id) AS number_ticket_odd,
                        COUNT(CASE WHEN cdtp.order_type = 0 THEN cdc.id END) AS number_ticket_line,
                        COUNT(CASE WHEN cdtp.order_type = 1 THEN cdc.id END) AS number_ticket_teetime,
                        COUNT(CASE WHEN cdtp.order_type = 2 THEN cdc.id END) AS number_ticket_combo,
                        COALESCE(SUM(cdc.price * cdc.number_of_players) - cdc.m_discount - ((cdc.order_total * cdc.f_discount / 100)), 0) AS total_revenue
                    FROM card_daily_checkin cdc
                    LEFT JOIN card_daily_tableprices cdtp ON cdtp.id = cdc.card_price_id
                    INNER JOIN card_daily_enroll cde ON cde.id = cdc.card_enroll_id 
                    WHERE cdc.tenant_id = @TenantId
                        AND (cdc.order_id IS NULL OR cdc.order_id = 0)
                        AND cdc.date_time BETWEEN @StartDate AND @EndDate
                        AND (cdc.parent_id IS NULL OR cdc.parent_id = 0)
                        AND cde.is_enable = 1
                        AND cde.is_daily_ticket = 1
                    GROUP BY DATE_FORMAT(cdc.date_time, '%Y-%m')
                )
                SELECT 
                    month_and_year,
                    number_ticket_odd,
                    number_ticket_line,
                    number_ticket_teetime,
                    number_ticket_combo,
                    total_revenue,
                    ROUND(
                        COALESCE(
                            ((number_ticket_odd - LAG(number_ticket_odd) OVER (ORDER BY month_and_year)) / 
                             NULLIF(LAG(number_ticket_odd) OVER (ORDER BY month_and_year), 0) * 100),
                            0
                        ),
                        2
                    ) AS growth_number_compared_first,
                    ROUND(
                        COALESCE(
                            ((total_revenue - LAG(total_revenue) OVER (ORDER BY month_and_year)) / 
                             NULLIF(LAG(total_revenue) OVER (ORDER BY month_and_year), 0) * 100),
                            0
                        ),
                        2
                    ) AS growth_revenue_compared_first
                FROM MonthlyStats
                ORDER BY month_and_year";
        }
        else
        {
            query = @"
                WITH QuarterlyStats AS (
                    SELECT
                        CONCAT(YEAR(cdc.date_time), '-Q', QUARTER(cdc.date_time)) AS month_and_year,
                        COUNT(cdc.id) AS number_ticket_odd,
                        COUNT(CASE WHEN cdtp.order_type = 0 THEN cdc.id END) AS number_ticket_line,
                        COUNT(CASE WHEN cdtp.order_type = 1 THEN cdc.id END) AS number_ticket_teetime,
                        COUNT(CASE WHEN cdtp.order_type = 2 THEN cdc.id END) AS number_ticket_combo,
                        COALESCE(SUM(cdc.price * cdc.number_of_players) - cdc.m_discount - ((cdc.order_total * cdc.f_discount / 100)), 0) AS total_revenue
                    FROM card_daily_checkin cdc
                    LEFT JOIN card_daily_tableprices cdtp ON cdtp.id = cdc.card_price_id
                    INNER JOIN card_daily_enroll cde ON cde.id = cdc.card_enroll_id 
                    WHERE cdc.tenant_id = @TenantId
                        AND (cdc.order_id IS NULL OR cdc.order_id = 0)
                        AND cdc.date_time BETWEEN @StartDate AND @EndDate
                        AND (cdc.parent_id IS NULL OR cdc.parent_id = 0)
                        AND cde.is_enable = 1
                        AND cde.is_daily_ticket = 1
                    GROUP BY YEAR(cdc.date_time), QUARTER(cdc.date_time)
                )
                SELECT 
                    month_and_year,
                    number_ticket_odd,
                    number_ticket_line,
                    number_ticket_teetime,
                    number_ticket_combo,
                    total_revenue,
                    ROUND(
                        COALESCE(
                            ((number_ticket_odd - LAG(number_ticket_odd) OVER (ORDER BY month_and_year)) / 
                             NULLIF(LAG(number_ticket_odd) OVER (ORDER BY month_and_year), 0) * 100),
                            0
                        ),
                        2
                    ) AS growth_number_compared_first,
                    ROUND(
                        COALESCE(
                            ((total_revenue - LAG(total_revenue) OVER (ORDER BY month_and_year)) / 
                             NULLIF(LAG(total_revenue) OVER (ORDER BY month_and_year), 0) * 100),
                            0
                        ),
                        2
                    ) AS growth_revenue_compared_first
                FROM QuarterlyStats
                ORDER BY month_and_year";
        }

        /* Execute query */
        var result = (await _dbConnection.QueryAsync<ReportServiceCustomerOddDto>(
            new CommandDefinition(
                commandText: query,
                parameters: parameters,
                cancellationToken: cancellationToken
            ))).AsList();

        return new CustomReportResponse<List<ReportServiceCustomerOddDto>>
        {
            status = 200,
            message = "Get report revenue from HLV successfully",
            data = result
        };
    }
    public async Task<CustomReturnDataExcel<List<ReportServiceCustomerOddDto>>> GetReportServiceCustomerOddReverseExportExcelAsync(
        string topic,
        int year,
        int by_month_or_precious,
        CancellationToken cancellationToken)
    {
        /* Check tenant id */
        var tenantId = await _tenantProvider.GetTenantIdAsync(cancellationToken);
        var tenant_code = await _tenantProvider.ExcuteGetTenantCode(tenantId, cancellationToken);
        /* Validate input */
        if (by_month_or_precious != 1 && by_month_or_precious != 2)
        {
            throw new BadRequestException("by_month_or_quarter must be 1 or 2");
        }

        if (year < 1900 || year > DateTime.Now.Year)
        {
            throw new BadRequestException("year must be greater than 1900 and less than or equal to current year");
        }

        /*Calculate date range */
        var currentMonth = DateTime.Now.Month;
        var currentQuarter = (currentMonth - 1) / 3 + 1;
        var startDate = new DateTime(year, 1, 1);
        var endDate = by_month_or_precious == 1
            ? new DateTime(year, currentMonth, DateTime.DaysInMonth(year, currentMonth))
            : new DateTime(year, currentQuarter * 3, DateTime.DaysInMonth(year, currentQuarter * 3));

        /* Base query parameters */
        var parameters = new
        {
            TenantId = tenantId,
            StartDate = startDate,
            EndDate = endDate,
        };
        string query;

        if (by_month_or_precious == 1)
        {
            query = @"
                WITH MonthlyStats AS (
                    SELECT
                        DATE_FORMAT(cdc.date_time, '%Y-%m') AS month_and_year,
                        COUNT(cdc.id) AS number_ticket_odd,
                        COUNT(CASE WHEN cdtp.order_type = 0 THEN cdc.id END) AS number_ticket_line,
                        COUNT(CASE WHEN cdtp.order_type = 1 THEN cdc.id END) AS number_ticket_teetime,
                        COUNT(CASE WHEN cdtp.order_type = 2 THEN cdc.id END) AS number_ticket_combo,
                        COALESCE(SUM(cdc.price * cdc.number_of_players) - cdc.m_discount - ((cdc.order_total * cdc.f_discount / 100)), 0) AS total_revenue
                    FROM card_daily_checkin cdc
                    LEFT JOIN card_daily_tableprices cdtp ON cdtp.id = cdc.card_price_id
                    INNER JOIN card_daily_enroll cde ON cde.id = cdc.card_enroll_id 
                    WHERE cdc.tenant_id = @TenantId
                        AND (cdc.order_id IS NULL OR cdc.order_id = 0)
                        AND cdc.date_time BETWEEN @StartDate AND @EndDate
                        AND (cdc.parent_id IS NULL OR cdc.parent_id = 0)
                        AND cde.is_enable = 1
                        AND cde.is_daily_ticket = 1
                    GROUP BY DATE_FORMAT(cdc.date_time, '%Y-%m')
                )
                SELECT 
                    month_and_year,
                    number_ticket_odd,
                    number_ticket_line,
                    number_ticket_teetime,
                    number_ticket_combo,
                    total_revenue,
                    ROUND(
                        COALESCE(
                            ((number_ticket_odd - LAG(number_ticket_odd) OVER (ORDER BY month_and_year)) / 
                             NULLIF(LAG(number_ticket_odd) OVER (ORDER BY month_and_year), 0) * 100),
                            0
                        ),
                        2
                    ) AS growth_number_compared_first,
                    ROUND(
                        COALESCE(
                            ((total_revenue - LAG(total_revenue) OVER (ORDER BY month_and_year)) / 
                             NULLIF(LAG(total_revenue) OVER (ORDER BY month_and_year), 0) * 100),
                            0
                        ),
                        2
                    ) AS growth_revenue_compared_first
                FROM MonthlyStats
                ORDER BY month_and_year";
        }
        else
        {
            query = @"
                WITH QuarterlyStats AS (
                    SELECT
                        CONCAT(YEAR(cdc.date_time), '-Q', QUARTER(cdc.date_time)) AS month_and_year,
                        COUNT(cdc.id) AS number_ticket_odd,
                        COUNT(CASE WHEN cdtp.order_type = 0 THEN cdc.id END) AS number_ticket_line,
                        COUNT(CASE WHEN cdtp.order_type = 1 THEN cdc.id END) AS number_ticket_teetime,
                        COUNT(CASE WHEN cdtp.order_type = 2 THEN cdc.id END) AS number_ticket_combo,
                        COALESCE(SUM(cdc.price * cdc.number_of_players) - cdc.m_discount - ((cdc.order_total * cdc.f_discount / 100)), 0) AS total_revenue
                    FROM card_daily_checkin cdc
                    LEFT JOIN card_daily_tableprices cdtp ON cdtp.id = cdc.card_price_id
                    INNER JOIN card_daily_enroll cde ON cde.id = cdc.card_enroll_id 
                    WHERE cdc.tenant_id = @TenantId
                        AND (cdc.order_id IS NULL OR cdc.order_id = 0)
                        AND cdc.date_time BETWEEN @StartDate AND @EndDate
                        AND (cdc.parent_id IS NULL OR cdc.parent_id = 0)
                        AND cde.is_enable = 1
                        AND cde.is_daily_ticket = 1
                    GROUP BY YEAR(cdc.date_time), QUARTER(cdc.date_time)
                )
                SELECT 
                    month_and_year,
                    number_ticket_odd,
                    number_ticket_line,
                    number_ticket_teetime,
                    number_ticket_combo,
                    total_revenue,
                    ROUND(
                        COALESCE(
                            ((number_ticket_odd - LAG(number_ticket_odd) OVER (ORDER BY month_and_year)) / 
                             NULLIF(LAG(number_ticket_odd) OVER (ORDER BY month_and_year), 0) * 100),
                            0
                        ),
                        2
                    ) AS growth_number_compared_first,
                    ROUND(
                        COALESCE(
                            ((total_revenue - LAG(total_revenue) OVER (ORDER BY month_and_year)) / 
                             NULLIF(LAG(total_revenue) OVER (ORDER BY month_and_year), 0) * 100),
                            0
                        ),
                        2
                    ) AS growth_revenue_compared_first
                FROM QuarterlyStats
                ORDER BY month_and_year";
        }


        /* Execute query */
        var result = (await _dbConnection.QueryAsync<ReportServiceCustomerOddDto>(
            new CommandDefinition(
                commandText: query,
                parameters: parameters,
                cancellationToken: cancellationToken
            ))).AsList();

        var fileName = $"Report_service_customer_odd_{DateTime.UtcNow.Ticks}.xlsx";
        var filePath = tenant_code + "/excel/exports/" + fileName;
        return new CustomReturnDataExcel<List<ReportServiceCustomerOddDto>>
        {
            config = new Configs
            {
                template_file = "BRD_BA_bao_cao_dich_vu_khach_le.xlsx",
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
                report_name = "BÁO CÁO DỊCH VỤ KHÁCH LẺ",
                start_date = startDate.ToString("yyyy-MM-dd"),
                end_date = endDate.ToString("yyyy-MM-dd"),
            },
            data = result
        };
    }
    #endregion
    #region report sv customer odd reverse
    public async Task<CustomReportResponse<List<ReportServiceCustomerOddReverseDto>>> GetReportServiceCustomerOddReverseAsync(
        string by_month_or_precious, /* 2025-07 or 2025-Q1 */
        CancellationToken cancellationToken)
    {
        /* Check tenant id */
        var tenantId = await _tenantProvider.GetTenantIdAsync(cancellationToken);

        /* Validate input */
        if (string.IsNullOrWhiteSpace(by_month_or_precious))
        {
            throw new BadRequestException("by_month_or_quarter cannot be null or empty");
        }

        /* Parse by Month or quarter */
        DateTime startDate, endDate;
        bool isMonthly = by_month_or_precious.Contains("-Q") ? false : true;
        if (isMonthly)
        {
            if (!Regex.IsMatch(by_month_or_precious, @"^\d{4}-\d{2}$"))
            {
                throw new BadRequestException("by_month_or_quarter must be in format YYYY-MM");
            }

            if (!DateTime.TryParseExact(by_month_or_precious, "yyyy-MM", CultureInfo.InvariantCulture, DateTimeStyles.None, out startDate))
            {
                throw new BadRequestException("Invalid date format for by_month_or_quarter");
            }
            endDate = startDate.AddMonths(1).AddDays(-1); // End of the month
        }
        else
        {
            if (!Regex.IsMatch(by_month_or_precious, @"^\d{4}-Q[1-4]$"))
            {
                throw new BadRequestException("by_month_or_quarter must be in format YYYY-Qn");
            }
            var parts = by_month_or_precious.Split('-');
            int year = int.Parse(parts[0]);
            int quarter = int.Parse(parts[1].Replace("Q", ""));
            startDate = new DateTime(year, (quarter - 1) * 3 + 1, 1);
            endDate = startDate.AddMonths(3).AddDays(-1);
        }

        /* Base query parameters */
        var parameters = new
        {
            TenantId = tenantId,
            StartDate = startDate,
            EndDate = endDate,
        };

        string query = isMonthly ?
            @"SELECT 
                DATE_FORMAT(cdc.date_time, '%Y-%m-%d') AS day_month_year,
                CASE 
                    WHEN cdc.member_id IS NOT NULL AND cdc.member_id != 0 THEN m.full_name 
                    ELSE cdc.customer_name 
                END AS customer_name,
                CASE 
                    WHEN cdc.member_id IS NOT NULL AND cdc.member_id != 0 THEN m.contact_tel 
                    ELSE cdc.customer_tel 
                END AS customer_tel,
                COALESCE(cdtp.name, '') AS type_service,
                COALESCE(SUM(cdc.price * cdc.number_of_players) - cdc.m_discount - ((cdc.order_total * cdc.f_discount / 100)), 0) AS total_revenue
            FROM card_daily_checkin cdc
            INNER JOIN card_daily_enroll cde ON cde.id = cdc.card_enroll_id 
            LEFT JOIN members m ON m.id = cdc.member_id
            LEFT JOIN card_daily_tableprices cdtp ON cdtp.id = cdc.card_price_id
            WHERE cdc.tenant_id = @TenantId
                AND (cdc.order_id IS NULL OR cdc.order_id = 0)
                AND cdc.date_time BETWEEN @StartDate AND @EndDate
                AND (cdc.parent_id IS NULL OR cdc.parent_id = 0)
                AND cde.is_enable = 1
                AND cde.is_daily_ticket = 1
            GROUP BY 
                DATE_FORMAT(cdc.date_time, '%Y-%m-%d'),
                cdc.member_id,
                cdc.customer_name
            ORDER BY cdc.date_time" :
            @"SELECT 
                DATE_FORMAT(cdc.date_time, '%Y-%m-%d') AS day_month_year,
                CASE 
                    WHEN cdc.member_id IS NOT NULL AND cdc.member_id != 0 THEN m.full_name 
                    ELSE cdc.customer_name 
                END AS customer_name,
                CASE 
                    WHEN cdc.member_id IS NOT NULL AND cdc.member_id != 0 THEN m.contact_tel 
                    ELSE cdc.customer_tel 
                END AS customer_tel,
                COALESCE(cdtp.name, '') AS type_service,
                COALESCE(SUM(cdc.price - cdc.m_discount - (cdc.order_total * cdc.f_discount / 100)), 0) AS total_revenue
            FROM card_daily_checkin cdc
            INNER JOIN card_daily_enroll cde ON cde.id = cdc.card_enroll_id 
            LEFT JOIN members m ON m.id = cdc.member_id
            LEFT JOIN card_daily_tableprices cdtp ON cdtp.id = cdc.card_price_id
            WHERE cdc.tenant_id = @TenantId
                AND (cdc.order_id IS NULL OR cdc.order_id = 0)
                AND cdc.date_time BETWEEN @StartDate AND @EndDate
                AND (cdc.parent_id IS NULL OR cdc.parent_id = 0)
                AND cde.is_enable = 1
                AND cde.is_daily_ticket = 1
            GROUP BY 
                DATE_FORMAT(cdc.date_time, '%Y-%m-%d'),
                cdc.member_id,
                cdc.customer_name
            ORDER BY cdc.date_time";

        /* Execute query */
        var result = (await _dbConnection.QueryAsync<ReportServiceCustomerOddReverseDto>(
            new CommandDefinition(
                commandText: query,
                parameters: parameters,
                cancellationToken: cancellationToken
            ))).AsList();

        return new CustomReportResponse<List<ReportServiceCustomerOddReverseDto>>
        {
            status = 200,
            message = result.Any() ? "Get report revenue by HLV successfully" : "No data found for the specified HLV and period",
            data = result.Any() ? result : new List<ReportServiceCustomerOddReverseDto>()
        };
    }
    public async Task<CustomReturnDataExcel<List<ReportServiceCustomerOddReverseDto>>> GetReportServiceCustomerOddReverseExportExcelAsync(
        string topic,
        string by_month_or_precious, /* 2025-07 or 2025-Q1 */
        CancellationToken cancellationToken)
    {
        /* check tenant id */
        var tenantId = await _tenantProvider.GetTenantIdAsync(cancellationToken);
        var tenant_code = await _tenantProvider.ExcuteGetTenantCode(tenantId, cancellationToken);
        /* Validate input */
        if (string.IsNullOrWhiteSpace(by_month_or_precious))
        {
            throw new BadRequestException("by_month_or_quarter cannot be null or empty");
        }


        /* Parse by Month or quarter */
        DateTime startDate, endDate;
        bool isMonthly = by_month_or_precious.Contains("-Q") ? false : true;
        if (isMonthly)
        {
            if (!Regex.IsMatch(by_month_or_precious, @"^\d{4}-\d{2}$"))
            {
                throw new BadRequestException("by_month_or_quarter must be in format YYYY-MM");
            }

            if (!DateTime.TryParseExact(by_month_or_precious, "yyyy-MM", CultureInfo.InvariantCulture, DateTimeStyles.None, out startDate))
            {
                throw new BadRequestException("Invalid date format for by_month_or_quarter");
            }
            endDate = startDate.AddMonths(1).AddDays(-1); // End of the month
        }
        else
        {
            if (!Regex.IsMatch(by_month_or_precious, @"^\d{4}-Q[1-4]$"))
            {
                throw new BadRequestException("by_month_or_quarter must be in format YYYY-Qn");
            }
            var parts = by_month_or_precious.Split('-');
            int year = int.Parse(parts[0]);
            int quarter = int.Parse(parts[1].Replace("Q", ""));
            startDate = new DateTime(year, (quarter - 1) * 3 + 1, 1);
            endDate = startDate.AddMonths(3).AddDays(-1);
        }
        /* Base query parameters */
        var parameters = new
        {
            TenantId = tenantId,
            StartDate = startDate,
            EndDate = endDate,
        };

        string query = isMonthly ?
            @"SELECT 
                DATE_FORMAT(cdc.date_time, '%Y-%m-%d') AS day_month_year,
                CASE 
                    WHEN cdc.member_id IS NOT NULL AND cdc.member_id != 0 THEN m.full_name 
                    ELSE cdc.customer_name 
                END AS customer_name,
                CASE 
                    WHEN cdc.member_id IS NOT NULL AND cdc.member_id != 0 THEN m.contact_tel 
                    ELSE cdc.customer_tel 
                END AS customer_tel,
                COALESCE(cdtp.name, '') AS type_service,
                COALESCE(SUM(cdc.price * cdc.number_of_players) - cdc.m_discount - ((cdc.order_total * cdc.f_discount / 100)), 0) AS total_revenue
            FROM card_daily_checkin cdc
            LEFT JOIN members m ON m.id = cdc.member_id
            LEFT JOIN card_daily_tableprices cdtp ON cdtp.id = cdc.card_price_id
            WHERE cdc.tenant_id = @TenantId
                AND (cdc.order_id IS NULL OR cdc.order_id = 0)
                AND cdc.date_time BETWEEN @StartDate AND @EndDate
            GROUP BY 
                DATE_FORMAT(cdc.date_time, '%Y-%m-%d'),
                cdc.member_id,
                cdc.customer_name
            ORDER BY cdc.date_time" :
            @"SELECT 
                DATE_FORMAT(cdc.date_time, '%Y-%m-%d') AS day_month_year,
                CASE 
                    WHEN cdc.member_id IS NOT NULL AND cdc.member_id != 0 THEN m.full_name 
                    ELSE cdc.customer_name 
                END AS customer_name,
                CASE 
                    WHEN cdc.member_id IS NOT NULL AND cdc.member_id != 0 THEN m.contact_tel 
                    ELSE cdc.customer_tel 
                END AS customer_tel,
                COALESCE(cdtp.name, '') AS type_service,
                COALESCE(SUM(cdc.price - cdc.m_discount - (cdc.order_total * cdc.f_discount / 100)), 0) AS total_revenue
            FROM card_daily_checkin cdc
            LEFT JOIN members m ON m.id = cdc.member_id
            LEFT JOIN card_daily_tableprices cdtp ON cdtp.id = cdc.card_price_id
            WHERE cdc.tenant_id = @TenantId
                AND (cdc.order_id IS NULL OR cdc.order_id = 0)
                AND cdc.date_time BETWEEN @StartDate AND @EndDate
            GROUP BY 
                DATE_FORMAT(cdc.date_time, '%Y-%m-%d'),
                cdc.member_id,
                cdc.customer_name
            ORDER BY cdc.date_time";

        /* Execute query */
        var result = (await _dbConnection.QueryAsync<ReportServiceCustomerOddReverseDto>(
            new CommandDefinition(
                commandText: query,
                parameters: parameters,
                cancellationToken: cancellationToken
            ))).AsList();

        var fileName = $"Report_service_customer_odd_{DateTime.UtcNow.Ticks}.xlsx";
        var filePath = tenant_code + "/excel/exports/" + fileName;
        return new CustomReturnDataExcel<List<ReportServiceCustomerOddReverseDto>>
        {
            config = new Configs
            {
                template_file = "BRD_BA_bao_cao_dich_vu_khach_le_truy_xuat_nguoc.xlsx",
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
                report_name = "BÁO CÁO DỊCH VỤ KHÁCH LẺ TRUY XUẤT NGƯỢC",
                start_date = startDate.ToString("yyyy-MM-dd"),
                end_date = endDate.ToString("yyyy-MM-dd"),
            },
            data = result
        };
    }
    #endregion
}
