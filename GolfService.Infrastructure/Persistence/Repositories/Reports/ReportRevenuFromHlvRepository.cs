using System.Data;
using System.Globalization;
using System.Text.RegularExpressions;
using Dapper;
using GolfService.Application.Common.Dtos.Reports.ReportRevenueFromHlv;
using GolfService.Application.Common.Dtos.Reports.ReportRevenueService;
using GolfService.Application.Common.Interfaces.Reports;
using GolfService.Application.Helper.Common;
using GolfService.Share.Handler;

namespace GolfService.Infrastructure.Persistence.Repositories.Reports;
public class ReportRevenuFromHlvRepository : IReportRevenueFromHlvRepositories
{
    private readonly IDbConnection _dbConnection;
    private readonly TenantProvider _tenantProvider;
    public ReportRevenuFromHlvRepository(IDbConnection dbConnection, TenantProvider tenantProvider)
    {
        _dbConnection = dbConnection;
        _tenantProvider = tenantProvider;
    }

    #region report revenue from HLV by SBDD
    public async Task<CustomReportResponse<List<ReportRevenueFromHvlBySbddDtos>>> ReportRevenueFromHvlBySbddAsync(
     int year,
     int by_month_or_precious,
     int[]? employeeIds,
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
            EmployeeIds = employeeIds
        };

        /* Build SQL query */
        string query;
        if (by_month_or_precious == 1)
        {
            query = @"SELECT
                    DATE_FORMAT(gd.date_time, '%Y-%m') AS month_year,
                    gd.employee_id AS id_hlv,
                    COALESCE(CONCAT(emp.first_name, ' ', emp.last_name), '') AS name_hlv,
                    COALESCE(
                        SUM(
                            CASE 
                                WHEN o.number_rehearsal + o.promotion_number_rehearsal > 0 
                                THEN (o.value_order / (o.number_rehearsal + o.promotion_number_rehearsal)) * 1.0
                                ELSE 0 
                            END
                        ) * COUNT(gd.order_id),
                        0
                    ) AS total_revenue
                FROM orders o
                INNER JOIN gym_daily gd ON gd.order_id = o.id AND gd.employee_id IS NOT NULL
                LEFT JOIN employees emp ON emp.id = gd.employee_id
                WHERE o.order_type = 2
                    AND o.tenant_id = @TenantId
                    AND gd.date_time BETWEEN @StartDate AND @EndDate
                    {0}
                GROUP BY 
                    DATE_FORMAT(gd.date_time, '%Y-%m'),
                    gd.employee_id
                ORDER BY DATE_FORMAT(gd.date_time, '%Y-%m')";
        }
        else
        {
            query = @"SELECT
                    CONCAT(YEAR(gd.date_time), '-Q', QUARTER(gd.date_time)) AS month_year,
                    gd.employee_id AS id_hlv,
                    COALESCE(CONCAT(emp.first_name, ' ', emp.last_name), '') AS name_hlv,
                    COALESCE(
                        SUM(
                            CASE 
                                WHEN o.number_rehearsal + o.promotion_number_rehearsal > 0 
                                THEN (o.value_order / (o.number_rehearsal + o.promotion_number_rehearsal)) * 1.0
                                ELSE 0 
                            END
                        ) * COUNT(gd.order_id),
                        0
                    ) AS total_revenueƯ
                FROM orders o
                INNER JOIN gym_daily gd ON gd.order_id = o.id AND gd.employee_id IS NOT NULL
                LEFT JOIN employees emp ON emp.id = gd.employee_id
                WHERE o.order_type = 2
                    AND o.tenant_id = @TenantId
                    AND gd.date_time BETWEEN @StartDate AND @EndDate
                    {0}
                GROUP BY 
                    CONCAT(YEAR(gd.date_time), '-Q', QUARTER(gd.date_time)),
                    gd.employee_id
                ORDER BY CONCAT(YEAR(gd.date_time), '-Q', QUARTER(gd.date_time))";
        }

        /* Apply employee filter */
        var employeeFilter = employeeIds != null && employeeIds.Any()
            ? "AND gd.employee_id IN @EmployeeIds"
            : "";
        query = string.Format(query, employeeFilter);

        /* Execute query */
        var result = (await _dbConnection.QueryAsync<ReportRevenueFromHvlBySbddDtos>(
            new CommandDefinition(
                commandText: query,
                parameters: parameters,
                cancellationToken: cancellationToken
            ))).AsList();

        return new CustomReportResponse<List<ReportRevenueFromHvlBySbddDtos>>
        {
            status = 200,
            message = "Get report revenue from HLV successfully",
            data = result
        };
    }

    public async Task<CustomReturnDataExcel<List<ReportRevenueFromHvlBySbddDtos>>> ExportReportRevenueFromHvlBySbddAsync(
        string topic,
        int year,
        int by_month_or_precious,
        int[]? employeeIds,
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
            EmployeeIds = employeeIds
        };

        /* Build SQL query */
        string query;
        if (by_month_or_precious == 1)
        {
            query = @"SELECT
                    DATE_FORMAT(gd.date_time, '%Y-%m') AS month_year,
                    gd.employee_id AS id_hlv,
                    COALESCE(CONCAT(emp.first_name, ' ', emp.last_name), '') AS name_hlv,
                    COALESCE(
                        SUM(
                            CASE 
                                WHEN o.number_rehearsal + o.promotion_number_rehearsal > 0 
                                THEN (o.value_order / (o.number_rehearsal + o.promotion_number_rehearsal)) * 1.0
                                ELSE 0 
                            END
                        ) * COUNT(gd.order_id),
                        0
                    ) AS total_revenue
                FROM orders o
                INNER JOIN gym_daily gd ON gd.order_id = o.id AND gd.employee_id IS NOT NULL
                LEFT JOIN employees emp ON emp.id = gd.employee_id
                WHERE o.order_type = 2
                    AND o.tenant_id = @TenantId
                    AND gd.date_time BETWEEN @StartDate AND @EndDate
                    {0}
                GROUP BY 
                    DATE_FORMAT(gd.date_time, '%Y-%m'),
                    gd.employee_id
                ORDER BY DATE_FORMAT(gd.date_time, '%Y-%m')";
        }
        else
        {
            query = @"SELECT
                    CONCAT(YEAR(gd.date_time), '-Q', QUARTER(gd.date_time)) AS month_year,
                    gd.employee_id AS id_hlv,
                    COALESCE(CONCAT(emp.first_name, ' ', emp.last_name), '') AS name_hlv,
                    COALESCE(
                        SUM(
                            CASE 
                                WHEN o.number_rehearsal + o.promotion_number_rehearsal > 0 
                                THEN (o.value_order / (o.number_rehearsal + o.promotion_number_rehearsal)) * 1.0
                                ELSE 0 
                            END
                        ) * COUNT(gd.order_id),
                        0
                    ) AS total_revenue
                FROM orders o
                INNER JOIN gym_daily gd ON gd.order_id = o.id AND gd.employee_id IS NOT NULL
                LEFT JOIN employees emp ON emp.id = gd.employee_id
                WHERE o.order_type = 2
                    AND o.tenant_id = @TenantId
                    AND gd.date_time BETWEEN @StartDate AND @EndDate
                    {0}
                GROUP BY 
                    CONCAT(YEAR(gd.date_time), '-Q', QUARTER(gd.date_time)),
                    gd.employee_id
                ORDER BY CONCAT(YEAR(gd.date_time), '-Q', QUARTER(gd.date_time))";
        }

        /* Apply employee filter */
        var employeeFilter = employeeIds != null && employeeIds.Any()
            ? "AND gd.employee_id IN @EmployeeIds"
            : "";
        query = string.Format(query, employeeFilter);

        /* Execute query */
        var result = (await _dbConnection.QueryAsync<ReportRevenueFromHvlBySbddDtos>(
            new CommandDefinition(
                commandText: query,
                parameters: parameters,
                cancellationToken: cancellationToken
            ))).AsList();

        var fileName = $"Report_revenue_from_hlv_{DateTime.UtcNow.Ticks}.xlsx";
        var filePath = tenant_code + "/excel/exports/" + fileName;
        return new CustomReturnDataExcel<List<ReportRevenueFromHvlBySbddDtos>>
        {
            config = new Configs
            {
                template_file = "BRD_BA_bao_cao_doanh_thu_tu_hlv_theo_so_buoi_da_day.xlsx",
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
                report_name = "BÁO CÁO DOANH THU TỪ HUẤN LUYỆN VIÊN THEO SỐ BUỔI ĐÃ DẠY",
                start_date = startDate.ToString("yyyy-MM-dd"),
                end_date = endDate.ToString("yyyy-MM-dd"),
            },
            data = result
        };
    }
    #endregion

    #region reort revenue from HLV by SDDD reverse
    public async Task<CustomReportResponse<List<ReportRevenueFromHlvBySdddReverseDtos>>> ReportRevenueFromHlvBySdddReverseAsync(
    string by_month_or_quarter, /* 2025-07 or 2025-Q1 */
    int id_hlv, /* Mã HLV để lọc */
    CancellationToken cancellationToken)
    {
        /* check tenant id */
        var tenantId = await _tenantProvider.GetTenantIdAsync(cancellationToken);
        /* Validate input */
        if (string.IsNullOrWhiteSpace(by_month_or_quarter))
        {
            throw new BadRequestException("by_month_or_quarter cannot be null or empty");
        }

        if (id_hlv <= 0)
        {
            throw new BadRequestException("id_hlv must be greater than 0");
        }

        /* Parse by Month or quarter */
        DateTime startDate, endDate;
        bool isMonthly = by_month_or_quarter.Contains("-Q") ? false : true;
        if (isMonthly)
        {
            if (!Regex.IsMatch(by_month_or_quarter, @"^\d{4}-\d{2}$"))
            {
                throw new BadRequestException("by_month_or_quarter must be in format YYYY-MM");
            }

            if (!DateTime.TryParseExact(by_month_or_quarter, "yyyy-MM", CultureInfo.InvariantCulture, DateTimeStyles.None, out startDate))
            {
                throw new BadRequestException("Invalid date format for by_month_or_quarter");
            }
            endDate = startDate.AddMonths(1).AddDays(-1); // End of the month
        }
        else
        {
            if (!Regex.IsMatch(by_month_or_quarter, @"^\d{4}-Q[1-4]$"))
            {
                throw new BadRequestException("by_month_or_quarter must be in format YYYY-Qn");
            }
            var parts = by_month_or_quarter.Split('-');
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
            IdHlv = id_hlv
        };

        string query = isMonthly ?
            @"SELECT
            DATE_FORMAT(gd.date_time, '%Y-%m') AS month_year,
            COALESCE(CONCAT(emp.first_name, ' ', emp.last_name), '') AS name_hlv,
            gd.employee_id AS id_hlv,
            COALESCE(m.full_name, '') AS name_member,
            COALESCE(tp.name, '') AS package_lesson,
            COALESCE(SUM(o.number_rehearsal + o.promotion_number_rehearsal), 0) AS total_number_session,
            COALESCE(COUNT(gd.order_id), 0) AS number_session_taught,
            COALESCE(o.value_order, 0) AS price_package,
            COALESCE(
                SUM(
                    CASE 
                        WHEN o.number_rehearsal + o.promotion_number_rehearsal > 0 
                        THEN o.value_order / (o.number_rehearsal + o.promotion_number_rehearsal)
                        ELSE 0 
                    END), 
                0
            ) AS price_tb_session,
            COALESCE(
                SUM(
                    CASE 
                        WHEN o.number_rehearsal + o.promotion_number_rehearsal > 0 
                        THEN o.value_order / (o.number_rehearsal + o.promotion_number_rehearsal)
                        ELSE 0 
                    END) * COUNT(gd.order_id), 0) AS revenue_foreach_lesson
        FROM orders o
        INNER JOIN gym_daily gd ON gd.order_id = o.id AND gd.employee_id IS NOT NULL
        LEFT JOIN employees emp ON emp.id = gd.employee_id
        LEFT JOIN members m ON m.id = o.member_id
        LEFT JOIN tableprices tp ON tp.id = o.table_price_id
        WHERE o.order_type = 2
            AND o.tenant_id = @TenantId
            AND gd.date_time BETWEEN @StartDate AND @EndDate
            AND gd.employee_id = @IdHlv
        GROUP BY 
            DATE_FORMAT(gd.date_time, '%Y-%m'),
            emp.id,
            m.id,
            tp.id,
            o.value_order
        ORDER BY DATE_FORMAT(gd.date_time, '%Y-%m');"
            :
            @"SELECT
            CONCAT(YEAR(gd.date_time), '-Q', QUARTER(gd.date_time)) AS month_year,
            COALESCE(CONCAT(emp.first_name, ' ', emp.last_name), '') AS name_hlv,
            gd.employee_id AS id_hlv,
            COALESCE(m.full_name, '') AS name_member,
            COALESCE(tp.name, '') AS package_lesson,
            COALESCE(SUM(o.number_rehearsal + o.promotion_number_rehearsal), 0) AS total_number_session,
            COALESCE(COUNT(gd.order_id), 0) AS number_session_taught,
            COALESCE(o.value_order, 0) AS price_package,
            COALESCE(
                SUM(
                    CASE 
                        WHEN o.number_rehearsal + o.promotion_number_rehearsal > 0 
                        THEN o.value_order / (o.number_rehearsal + o.promotion_number_rehearsal)
                        ELSE 0 
                    END), 
                0
            ) AS price_tb_session,
            COALESCE(
                SUM(
                    CASE 
                        WHEN o.number_rehearsal + o.promotion_number_rehearsal > 0 
                        THEN o.value_order / (o.number_rehearsal + o.promotion_number_rehearsal)
                        ELSE 0 
                    END) * COUNT(gd.order_id), 0) AS revenue_foreach_lesson
        FROM orders o
        INNER JOIN gym_daily gd ON gd.order_id = o.id AND gd.employee_id IS NOT NULL
        LEFT JOIN employees emp ON emp.id = gd.employee_id
        LEFT JOIN members m ON m.id = o.member_id
        LEFT JOIN tableprices tp ON tp.id = o.table_price_id
        WHERE o.order_type = 2
            AND o.tenant_id = @TenantId
            AND gd.date_time BETWEEN @StartDate AND @EndDate
            AND gd.employee_id = @IdHlv
        GROUP BY 
            YEAR(gd.date_time),
            QUARTER(gd.date_time),
            emp.id,
            m.id,
            tp.id,
            o.value_order
        ORDER BY YEAR(gd.date_time), QUARTER(gd.date_time);";

        /* Execute query */
        var result = (await _dbConnection.QueryAsync<ReportRevenueFromHlvBySdddReverseDtos>(
            new CommandDefinition(
                commandText: query,
                parameters: parameters,
                cancellationToken: cancellationToken
            ))).AsList();

        return new CustomReportResponse<List<ReportRevenueFromHlvBySdddReverseDtos>>
        {
            status = 200,
            message = result.Any() ? "Get report revenue by HLV successfully" : "No data found for the specified HLV and period",
            data = result.Any() ? result : new List<ReportRevenueFromHlvBySdddReverseDtos>()
        };
    }

    public async Task<CustomReturnDataExcel<List<ReportRevenueFromHlvBySdddReverseDtos>>> ExportReportRevenueFromHlvBySdddReverseAsync(
        string topic,
        string by_month_or_quarter, /* 2025-07 or 2025-Q1 */
        int id_hlv, /* Mã HLV để lọc */
        CancellationToken cancellationToken)
    {
        /* check tenant id */
        var tenantId = await _tenantProvider.GetTenantIdAsync(cancellationToken);
        var tenant_code = await _tenantProvider.ExcuteGetTenantCode(tenantId, cancellationToken);
        /* Validate input */
        if (string.IsNullOrWhiteSpace(by_month_or_quarter))
        {
            throw new BadRequestException("by_month_or_quarter cannot be null or empty");
        }

        if (id_hlv <= 0)
        {
            throw new BadRequestException("id_hlv must be greater than 0");
        }

        /* Parse by Month or quarter */
        DateTime startDate, endDate;
        bool isMonthly = by_month_or_quarter.Contains("-Q") ? false : true;
        if (isMonthly)
        {
            if (!Regex.IsMatch(by_month_or_quarter, @"^\d{4}-\d{2}$"))
            {
                throw new BadRequestException("by_month_or_quarter must be in format YYYY-MM");
            }

            if (!DateTime.TryParseExact(by_month_or_quarter, "yyyy-MM", CultureInfo.InvariantCulture, DateTimeStyles.None, out startDate))
            {
                throw new BadRequestException("Invalid date format for by_month_or_quarter");
            }
            endDate = startDate.AddMonths(1).AddDays(-1); // End of the month
        }
        else
        {
            if (!Regex.IsMatch(by_month_or_quarter, @"^\d{4}-Q[1-4]$"))
            {
                throw new BadRequestException("by_month_or_quarter must be in format YYYY-Qn");
            }
            var parts = by_month_or_quarter.Split('-');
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
            IdHlv = id_hlv
        };

        string query = isMonthly ?
            @"SELECT
            DATE_FORMAT(gd.date_time, '%Y-%m') AS month_year,
            COALESCE(CONCAT(emp.first_name, ' ', emp.last_name), '') AS name_hlv,
            gd.employee_id AS id_hlv,
            COALESCE(m.full_name, '') AS name_member,
            COALESCE(tp.name, '') AS package_lesson,
            COALESCE(SUM(o.number_rehearsal + o.promotion_number_rehearsal), 0) AS total_number_session,
            COALESCE(COUNT(gd.order_id), 0) AS number_session_taught,
            COALESCE(o.value_order, 0) AS price_package,
            COALESCE(
                SUM(
                    CASE 
                        WHEN o.number_rehearsal + o.promotion_number_rehearsal > 0 
                        THEN o.value_order / (o.number_rehearsal + o.promotion_number_rehearsal)
                        ELSE 0 
                    END), 
                0
            ) AS price_tb_session,
            COALESCE(
                SUM(
                    CASE 
                        WHEN o.number_rehearsal + o.promotion_number_rehearsal > 0 
                        THEN o.value_order / (o.number_rehearsal + o.promotion_number_rehearsal)
                        ELSE 0 
                    END) * COUNT(gd.order_id), 0) AS revenue_foreach_lesson
        FROM orders o
        INNER JOIN gym_daily gd ON gd.order_id = o.id AND gd.employee_id IS NOT NULL
        LEFT JOIN employees emp ON emp.id = gd.employee_id
        LEFT JOIN members m ON m.id = o.member_id
        LEFT JOIN tableprices tp ON tp.id = o.table_price_id
        WHERE o.order_type = 2
            AND o.tenant_id = @TenantId
            AND gd.date_time BETWEEN @StartDate AND @EndDate
            AND gd.employee_id = @IdHlv
        GROUP BY 
            DATE_FORMAT(gd.date_time, '%Y-%m'),
            emp.id,
            m.id,
            tp.id,
            o.value_order
        ORDER BY DATE_FORMAT(gd.date_time, '%Y-%m');"
            :
            @"SELECT
            CONCAT(YEAR(gd.date_time), '-Q', QUARTER(gd.date_time)) AS month_year,
            COALESCE(CONCAT(emp.first_name, ' ', emp.last_name), '') AS name_hlv,
            gd.employee_id AS id_hlv,
            COALESCE(m.full_name, '') AS name_member,
            COALESCE(tp.name, '') AS package_lesson,
            COALESCE(SUM(o.number_rehearsal + o.promotion_number_rehearsal), 0) AS total_number_session,
            COALESCE(COUNT(gd.order_id), 0) AS number_session_taught,
            COALESCE(o.value_order, 0) AS price_package,
            COALESCE(
                SUM(
                    CASE 
                        WHEN o.number_rehearsal + o.promotion_number_rehearsal > 0 
                        THEN o.value_order / (o.number_rehearsal + o.promotion_number_rehearsal)
                        ELSE 0 
                    END), 
                0
            ) AS price_tb_session,
            COALESCE(
                SUM(
                    CASE 
                        WHEN o.number_rehearsal + o.promotion_number_rehearsal > 0 
                        THEN o.value_order / (o.number_rehearsal + o.promotion_number_rehearsal)
                        ELSE 0 
                    END) * COUNT(gd.order_id), 0) AS revenue_foreach_lesson
        FROM orders o
        INNER JOIN gym_daily gd ON gd.order_id = o.id AND gd.employee_id IS NOT NULL
        LEFT JOIN employees emp ON emp.id = gd.employee_id
        LEFT JOIN members m ON m.id = o.member_id
        LEFT JOIN tableprices tp ON tp.id = o.table_price_id
        WHERE o.order_type = 2
            AND o.tenant_id = @TenantId
            AND gd.date_time BETWEEN @StartDate AND @EndDate
            AND gd.employee_id = @IdHlv
        GROUP BY 
            YEAR(gd.date_time),
            QUARTER(gd.date_time),
            emp.id,
            m.id,
            tp.id,
            o.value_order
        ORDER BY YEAR(gd.date_time), QUARTER(gd.date_time);";

        /* Execute query */
        var result = (await _dbConnection.QueryAsync<ReportRevenueFromHlvBySdddReverseDtos>(
            new CommandDefinition(
                commandText: query,
                parameters: parameters,
                cancellationToken: cancellationToken
            ))).AsList();

        var fileName = $"Report_revenue_from_hlv_{DateTime.UtcNow.Ticks}.xlsx";
        var filePath = tenant_code + "/excel/exports/" + fileName;
        return new CustomReturnDataExcel<List<ReportRevenueFromHlvBySdddReverseDtos>>
        {
            config = new Configs
            {
                template_file = "BRD_BA_bao_cao_doanh_thu_tu_hlv_theo_so_buoi_da_day_reverse.xlsx",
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
                report_name = "BÁO CÁO DOANH THU TỪ HUẤN LUYỆN VIÊN THEO SỐ BUỔI ĐÃ DẠY TRUY SUẤT NGƯỢC",
                start_date = startDate.ToString("yyyy-MM-dd"),
                end_date = endDate.ToString("yyyy-MM-dd"),
            },
            data = result
        };
    }
    #endregion
}
