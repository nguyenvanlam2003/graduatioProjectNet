using System.Data;
using Dapper;
using GolfService.Application.Common.Dtos.Reports.ReportCustomerComeback;
using GolfService.Application.Common.Dtos.Reports.ReportRevenueService;
using GolfService.Application.Common.Interfaces.Reports;
using GolfService.Application.Helper.Common;
using GolfService.Share.Handler;

namespace GolfService.Infrastructure.Persistence.Repositories.Reports;

public class ReportCustomerCombackRepository : IReportCustomerComebackRepositories
{
    private readonly IDbConnection _dbConnection;
    private readonly TenantProvider _tenantProvider;

    public ReportCustomerCombackRepository(IDbConnection dbConnection, TenantProvider tenantProvider)
    {
        _dbConnection = dbConnection;
        _tenantProvider = tenantProvider;
    }

    public async Task<CustomReportResponse<List<ReportCustomerComebackDtos>>> ReportCustomerCombackAsync(
        int year,
        int by_month_or_precious,
        CancellationToken cancellationToken)
    {
        /* Check tenant id */
        var tenantId = await _tenantProvider.GetTenantIdAsync(cancellationToken);

        /* Validate input */
        if (by_month_or_precious != 1 && by_month_or_precious != 2)
        {
            throw new BadRequestException("by_month_or_quarter must be 1 or 2");
        }

        if (year < 1900 || year > DateTime.Now.Year)
        {
            throw new BadRequestException("year must be greater than 1900 and less than or equal to current year");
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

        /* Build SQL query */
        string query;
        if (by_month_or_precious == 1)
        {
            query = @"
                WITH customer_checkins AS (
                    SELECT
                        DATE_FORMAT(date_time, '%Y-%m') AS month_year,
                        COALESCE(member_id, 0) AS customer_id,
                        date_time
                    FROM card_daily_checkin
                    WHERE
                        tenant_id = @TenantId
                        AND (order_id IS NULL OR order_id = 0)
                        AND (member_id IS NOT NULL AND member_id != 0)
                        AND date_time BETWEEN @StartDate AND @EndDate
                ),
                customer_first_appearance AS (
                    SELECT
                        customer_id,
                        MIN(month_year) AS first_month
                    FROM customer_checkins
                    GROUP BY customer_id
                )
                SELECT
                    c.month_year,
                    COUNT(*) AS number_ticket_odd,
                    COUNT(CASE WHEN c.month_year = f.first_month THEN 1 END) AS number_customer,
                    COUNT(DISTINCT CASE WHEN c.month_year = f.first_month THEN c.customer_id END) AS new_customers,
                    COUNT(DISTINCT CASE WHEN c.month_year > f.first_month THEN c.customer_id END) AS comeback_customer,
                    ROUND(
                        (COUNT(DISTINCT CASE WHEN c.month_year > f.first_month THEN c.customer_id END) /
                         COUNT(DISTINCT c.customer_id) * 100), 2
                    ) AS proportion_comeback
                FROM customer_checkins c
                JOIN customer_first_appearance f ON c.customer_id = f.customer_id
                GROUP BY c.month_year
                ORDER BY c.month_year;
            ";
        }
        else
        {
            query = @"
                WITH customer_checkins AS (
                    SELECT
                        CONCAT(YEAR(date_time), '-', LPAD(QUARTER(date_time), 2, '0')) AS quarter_year,
                        COALESCE(member_id, 0) AS customer_id,
                        date_time
                    FROM card_daily_checkin
                    WHERE
                        tenant_id = @TenantId
                        AND (order_id IS NULL OR order_id = 0)
                        AND (member_id IS NOT NULL AND member_id != 0)
                        AND date_time BETWEEN @StartDate AND @EndDate
                ),
                customer_first_appearance AS (
                    SELECT
                        customer_id,
                        MIN(quarter_year) AS first_quarter
                    FROM customer_checkins
                    GROUP BY customer_id
                )
                SELECT
                    c.quarter_year AS month_year,
                    COUNT(*) AS number_ticket_odd,
                    COUNT(CASE WHEN c.quarter_year = f.first_quarter THEN 1 END) AS number_customer,
                    COUNT(DISTINCT CASE WHEN c.quarter_year = f.first_quarter THEN c.customer_id END) AS new_customers,
                    COUNT(DISTINCT CASE WHEN c.quarter_year > f.first_quarter THEN c.customer_id END) AS comeback_customer,
                    ROUND(
                        (COUNT(DISTINCT CASE WHEN c.quarter_year > f.first_quarter THEN c.customer_id END) /
                         COUNT(DISTINCT c.customer_id) * 100), 2
                    ) AS proportion_comeback
                FROM customer_checkins c
                JOIN customer_first_appearance f ON c.customer_id = f.customer_id
                GROUP BY c.quarter_year
                ORDER BY c.quarter_year;
            ";
        }

        /* Execute query */
        var result = (await _dbConnection.QueryAsync<ReportCustomerComebackDtos>(
            new CommandDefinition(
                commandText: query,
                parameters: parameters,
                cancellationToken: cancellationToken
            ))).AsList();

        return new CustomReportResponse<List<ReportCustomerComebackDtos>>
        {
            status = 200,
            message = "Get report customer comeback successfully",
            data = result
        };
    }

    public async Task<CustomReturnDataExcel<List<ReportCustomerComebackDtos>>> ReportCustomerCombackExportExcelAsync(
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

        /* Build SQL query */
        string query;
        if (by_month_or_precious == 1)
        {
            query = @"
                WITH customer_checkins AS (
                    SELECT
                        DATE_FORMAT(date_time, '%Y-%m') AS month_year,
                        COALESCE(member_id, 0) AS customer_id,
                        date_time
                    FROM card_daily_checkin
                    WHERE
                        tenant_id = @TenantId
                        AND (order_id IS NULL OR order_id = 0)
                        AND (member_id IS NOT NULL AND member_id != 0)
                        AND date_time BETWEEN @StartDate AND @EndDate
                ),
                customer_first_appearance AS (
                    SELECT
                        customer_id,
                        MIN(month_year) AS first_month
                    FROM customer_checkins
                    GROUP BY customer_id
                )
                SELECT
                    c.month_year,
                    COUNT(*) AS number_ticket_odd,
                    COUNT(CASE WHEN c.month_year = f.first_month THEN 1 END) AS number_customer,
                    COUNT(DISTINCT CASE WHEN c.month_year = f.first_month THEN c.customer_id END) AS new_customers,
                    COUNT(DISTINCT CASE WHEN c.month_year > f.first_month THEN c.customer_id END) AS comeback_customer,
                    ROUND(
                        (COUNT(DISTINCT CASE WHEN c.month_year > f.first_month THEN c.customer_id END) /
                         COUNT(DISTINCT c.customer_id) * 100), 2
                    ) AS proportion_comeback
                FROM customer_checkins c
                JOIN customer_first_appearance f ON c.customer_id = f.customer_id
                GROUP BY c.month_year
                ORDER BY c.month_year;
            ";
        }
        else
        {
            query = @"
                WITH customer_checkins AS (
                    SELECT
                        CONCAT(YEAR(date_time), '-', LPAD(QUARTER(date_time), 2, '0')) AS quarter_year,
                        COALESCE(member_id, 0) AS customer_id,
                        date_time
                    FROM card_daily_checkin
                    WHERE
                        tenant_id = @TenantId
                        AND (order_id IS NULL OR order_id = 0)
                        AND (member_id IS NOT NULL AND member_id != 0)
                        AND date_time BETWEEN @StartDate AND @EndDate
                ),
                customer_first_appearance AS (
                    SELECT
                        customer_id,
                        MIN(quarter_year) AS first_quarter
                    FROM customer_checkins
                    GROUP BY customer_id
                )
                SELECT
                    c.quarter_year AS month_year,
                    COUNT(*) AS number_ticket_odd,
                    COUNT(CASE WHEN c.quarter_year = f.first_quarter THEN 1 END) AS number_customer,
                    COUNT(DISTINCT CASE WHEN c.quarter_year = f.first_quarter THEN c.customer_id END) AS new_customers,
                    COUNT(DISTINCT CASE WHEN c.quarter_year > f.first_quarter THEN c.customer_id END) AS comeback_customer,
                    ROUND(
                        (COUNT(DISTINCT CASE WHEN c.quarter_year > f.first_quarter THEN c.customer_id END) /
                         COUNT(DISTINCT c.customer_id) * 100), 2
                    ) AS proportion_comeback
                FROM customer_checkins c
                JOIN customer_first_appearance f ON c.customer_id = f.customer_id
                GROUP BY c.quarter_year
                ORDER BY c.quarter_year;
            ";
        }

        /* Execute query */
        var result = (await _dbConnection.QueryAsync<ReportCustomerComebackDtos>(
            new CommandDefinition(
                commandText: query,
                parameters: parameters,
                cancellationToken: cancellationToken
            ))).AsList();

        var fileName = $"Report_customer_comeback_{DateTime.UtcNow.Ticks}.xlsx";
        var filePath = tenant_code + "/excel/exports/" + fileName;
        return new CustomReturnDataExcel<List<ReportCustomerComebackDtos>>
        {
            config = new Configs
            {
                template_file = "BRD_BA_bao_cao_khach_hang_quay_lai.xlsx",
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
                report_name = "BÁO CÁO DOANH KHÁCH HÀNG QUAY LẠI",
                start_date = startDate.ToString("yyyy-MM-dd"),
                end_date = endDate.ToString("yyyy-MM-dd"),
            },
            data = result
        };

    }
}
