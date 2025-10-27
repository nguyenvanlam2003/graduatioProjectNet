using System.Data;
using System.Globalization;
using System.Text.RegularExpressions;
using Dapper;
using GolfService.Application.Common.Dtos.Reports.ReportRevenueHLV;
using GolfService.Application.Common.Dtos.Reports.ReportRevenueService;
using GolfService.Application.Common.Interfaces.Reports;
using GolfService.Application.Helper.Common;
using GolfService.Share.Handler;
namespace GolfService.Infrastructure.Persistence.Repositories.Reports;

public class ReportRevenueHvlRepository : IReportRevenueByHLVRepositories
{
    private readonly IDbConnection _dbConnection;
    private readonly TenantProvider _tenantProvider;

    public ReportRevenueHvlRepository(IDbConnection dbConnection, TenantProvider tenantProvider)
    {
        _dbConnection = dbConnection;
        _tenantProvider = tenantProvider;
    }

    #region report revenue by hlv 
    public async Task<CustomReportResponse<List<ReportRevenueHlvResponse>>> ReportRevenueByHLVRepositoriesAsync(
        int year,
        int by_month_or_quarter, /* 1: by month, 2: by quarter */
        int[]? employeeIds,
        CancellationToken cancellationToken)
    {
        /* Check tenant ID */
        var tenantId = await _tenantProvider.GetTenantIdAsync(cancellationToken);

        /* Validate inputs */
        if (by_month_or_quarter != 1 && by_month_or_quarter != 2)
        {
            throw new BadRequestException("by_month_or_quarter must be 1 or 2");
        }

        if (year < 1900 || year > DateTime.Now.Year)
        {
            throw new BadRequestException("Invalid year provided");
        }

        /* Calculate date range */
        var currentMonth = DateTime.Now.Month;
        var currentQuarter = (currentMonth - 1) / 3 + 1;
        var startDate = new DateTime(year, 1, 1);
        var endDate = by_month_or_quarter == 1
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

        /* Build query */
        string query;
        if (by_month_or_quarter == 1)
        {
            query = @"
                SELECT 
                    DATE_FORMAT(o.order_date, '%Y-%m') AS month_and_quarter,
                    COALESCE(CONCAT(emp.first_name, ' ', emp.last_name), '') AS name_hlv,
                    op.employee_id AS id_hlv,
                    COALESCE(SUM(o.total_order * (op.commission_rate / 100)), 0) AS total_revenue
                FROM orders o
                INNER JOIN order_pts op ON op.order_id = o.id AND op.employee_id IS NOT NULL
                LEFT JOIN employees emp ON emp.id = op.employee_id
                WHERE o.order_type IN (1, 2)
                    AND o.tenant_id = @TenantId
                    AND o.order_date BETWEEN @StartDate AND @EndDate
                    {0}
                GROUP BY 
                    DATE_FORMAT(o.order_date, '%Y-%m'),
                    COALESCE(CONCAT(emp.first_name, ' ', emp.last_name), '')
                ORDER BY DATE_FORMAT(o.order_date, '%Y-%m')";
        }
        else
        {
            query = @"
                SELECT 
                    CONCAT(YEAR(o.order_date), '-Q', QUARTER(o.order_date)) AS month_and_quarter,
                    COALESCE(CONCAT(emp.first_name, ' ', emp.last_name), '') AS name_hlv,
                    op.employee_id AS id_hlv,
                    COALESCE(SUM(o.total_order * (op.commission_rate / 100)), 0) AS total_revenue
                FROM orders o
                INNER JOIN order_pts op ON op.order_id = o.id AND op.employee_id IS NOT NULL
                LEFT JOIN employees emp ON emp.id = op.employee_id
                WHERE o.order_type IN (1, 2)
                    AND o.tenant_id = @TenantId
                    AND o.order_date BETWEEN @StartDate AND @EndDate
                    {0}
                GROUP BY 
                    CONCAT(YEAR(o.order_date), '-Q', QUARTER(o.order_date)),
                    COALESCE(CONCAT(emp.first_name, ' ', emp.last_name), '')
                ORDER BY CONCAT(YEAR(o.order_date), '-Q', QUARTER(o.order_date))";
        }

        var employeeFilter = employeeIds != null && employeeIds.Any()
            ? "AND op.employee_id IN @EmployeeIds"
            : "";
        query = string.Format(query, employeeFilter);

        /* Execute query */
        var result = (await _dbConnection.QueryAsync<ReportRevenueHlvResponse>(
            new CommandDefinition(
                commandText: query,
                parameters: parameters,
                cancellationToken: cancellationToken
            ))).AsList();

        return new CustomReportResponse<List<ReportRevenueHlvResponse>>
        {
            status = 200,
            message = "Get report revenue by HLV successfully",
            data = result
        };
    }

    public async Task<CustomReturnDataExcel<List<ReportRevenueHlvResponse>>> ReportRevenueByHLVExcelAsync(
        string topic,
        int year,
        int by_month_or_precious,
         int[]? employeeIds,
        CancellationToken cancellationToken
    )
    {
        /* Check tenant ID */
        var tenantId = await _tenantProvider.GetTenantIdAsync(cancellationToken);
        var tenant_code = await _tenantProvider.ExcuteGetTenantCode(tenantId, cancellationToken);
        /* Validate inputs */
        if (by_month_or_precious != 1 && by_month_or_precious != 2)
        {
            throw new BadRequestException("by_month_or_quarter must be 1 or 2");
        }

        if (year < 1900 || year > DateTime.Now.Year)
        {
            throw new BadRequestException("Invalid year provided");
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

        /* Build query */
        string query;
        if (by_month_or_precious == 1)
        {
            query = @"
                SELECT 
                    DATE_FORMAT(o.order_date, '%Y-%m') AS month_and_quarter,
                    COALESCE(CONCAT(emp.first_name, ' ', emp.last_name), '') AS name_hlv,
                    op.employee_id AS id_hlv,
                    COALESCE(SUM(o.total_order * (op.commission_rate / 100)), 0) AS total_revenue
                FROM orders o
                INNER JOIN order_pts op ON op.order_id = o.id AND op.employee_id IS NOT NULL
                LEFT JOIN employees emp ON emp.id = op.employee_id
                WHERE o.order_type IN (1, 2)
                    AND o.tenant_id = @TenantId
                    AND o.order_date BETWEEN @StartDate AND @EndDate
                    {0}
                GROUP BY 
                    DATE_FORMAT(o.order_date, '%Y-%m'),
                    COALESCE(CONCAT(emp.first_name, ' ', emp.last_name), '')
                ORDER BY DATE_FORMAT(o.order_date, '%Y-%m')";
        }
        else
        {
            query = @"
                SELECT 
                    CONCAT(YEAR(o.order_date), '-Q', QUARTER(o.order_date)) AS month_and_quarter,
                    COALESCE(CONCAT(emp.first_name, ' ', emp.last_name), '') AS name_hlv,
                    op.employee_id AS id_hlv,
                    COALESCE(SUM(o.total_order * (op.commission_rate / 100)), 0) AS total_revenue
                FROM orders o
                INNER JOIN order_pts op ON op.order_id = o.id AND op.employee_id IS NOT NULL
                LEFT JOIN employees emp ON emp.id = op.employee_id
                WHERE o.order_type IN (1, 2)
                    AND o.tenant_id = @TenantId
                    AND o.order_date BETWEEN @StartDate AND @EndDate
                    {0}
                GROUP BY 
                    CONCAT(YEAR(o.order_date), '-Q', QUARTER(o.order_date)),
                    COALESCE(CONCAT(emp.first_name, ' ', emp.last_name), '')
                ORDER BY CONCAT(YEAR(o.order_date), '-Q', QUARTER(o.order_date))";
        }

        var employeeFilter = employeeIds != null && employeeIds.Any()
            ? "AND op.employee_id IN @EmployeeIds"
            : "/* Select all employees */";
        query = string.Format(query, employeeFilter);

        /* Execute query */
        var result = (await _dbConnection.QueryAsync<ReportRevenueHlvResponse>(
            new CommandDefinition(
                commandText: query,
                parameters: parameters,
                cancellationToken: cancellationToken
            ))).AsList();

        var fileName = $"Report_revenue_hlv_{DateTime.UtcNow.Ticks}.xlsx";
        var filePath = tenant_code + "/excel/exports/" + fileName;
        return new CustomReturnDataExcel<List<ReportRevenueHlvResponse>>
        {
            config = new Configs
            {
                template_file = "BRD_BA_bao_cao_doanh_thu_hlv.xlsx",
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
                report_name = "BÁO CÁO DOANH THU HUẤN LUYỆN VIÊN",
                start_date = startDate.ToString("yyyy-MM-dd"),
                end_date = endDate.ToString("yyyy-MM-dd"),
            },
            data = result
        };
    }
    #endregion

    #region report revenue by hlv reverse
    public async Task<CustomReportResponse<List<ReportRevenueHlvReverseResponse>>> ReportRevenueByHLVReverseRepositoriesAsync(
    string by_month_or_quarter, /* 2025-07 or 2025-Q1 */
    int id_hlv, /* Mã HLV để lọc */
    CancellationToken cancellationToken)
    {
        /* Check tenant ID */
        var tenantId = await _tenantProvider.GetTenantIdAsync(cancellationToken);

        /* Validate inputs */
        if (string.IsNullOrWhiteSpace(by_month_or_quarter))
        {
            throw new BadRequestException("by_month_or_quarter cannot be empty");
        }

        if (id_hlv <= 0)
        {
            throw new BadRequestException("id_hlv must be a positive integer");
        }

        /* Parse by_month_or_quarter */
        DateTime startDate, endDate;
        bool isMonthly = by_month_or_quarter.Contains("-Q") ? false : true;

        if (isMonthly)
        {
            if (!Regex.IsMatch(by_month_or_quarter, @"^\d{4}-\d{2}$"))
            {
                throw new BadRequestException("by_month_or_quarter must be in format YYYY-MM (e.g., 2025-07)");
            }

            if (!DateTime.TryParseExact(by_month_or_quarter, "yyyy-MM", CultureInfo.InvariantCulture, DateTimeStyles.None, out startDate))
            {
                throw new BadRequestException("Invalid by_month_or_quarter format");
            }

            endDate = startDate.AddMonths(1).AddDays(-1);
        }
        else
        {
            if (!Regex.IsMatch(by_month_or_quarter, @"^\d{4}-Q[1-4]$"))
            {
                throw new BadRequestException("by_month_or_quarter must be in format YYYY-QN (e.g., 2025-Q1)");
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

        /* Build query */
        string query = isMonthly
            ? @"
            SELECT 
                DATE_FORMAT(o.order_date, '%Y-%m') AS month_and_quarter,
                COALESCE(CONCAT(emp.first_name, ' ', emp.last_name), 'Unknown') AS name_hlv,
                op.employee_id AS id_hlv,
                COALESCE(tp.name, 'Unknown') AS package_service_name,
                COALESCE(COUNT(o.id) * (op.commission_rate / 100), 0) AS number_package_sell,
                COALESCE(tp.total_price, 0) AS package_price,
                COALESCE(SUM(o.total_order * (op.commission_rate / 100)), 0) AS revenue_actual,
                COALESCE(tp.total_price, 0) * COALESCE(COUNT(o.id) * (op.commission_rate / 100), 0) AS revenue_foreach_package
            FROM orders o
            INNER JOIN order_pts op ON op.order_id = o.id
            LEFT JOIN employees emp ON emp.id = op.employee_id
            LEFT JOIN tableprices tp ON tp.id = o.table_price_id
            WHERE o.order_type IN (1, 2)
                AND o.tenant_id = @TenantId
                AND o.order_date BETWEEN @StartDate AND @EndDate
                AND op.employee_id = @IdHlv
            GROUP BY
                DATE_FORMAT(o.order_date, '%Y-%m'),
                COALESCE(CONCAT(emp.first_name, ' ', emp.last_name), 'Unknown'),
                op.employee_id,
                tp.id
            ORDER BY DATE_FORMAT(o.order_date, '%Y-%m')"
            : @"
            SELECT 
                CONCAT(YEAR(o.order_date), '-Q', QUARTER(o.order_date)) AS month_and_quarter,
                COALESCE(CONCAT(emp.first_name, ' ', emp.last_name), 'Unknown') AS name_hlv,
                op.employee_id AS id_hlv,
                COALESCE(tp.name, 'Unknown') AS package_service_name,
                COALESCE(COUNT(o.id) * (op.commission_rate / 100), 0) AS number_package_sell,
                COALESCE(tp.total_price, 0) AS package_price,
                COALESCE(SUM(o.total_order * (op.commission_rate / 100)), 0) AS revenue_actual,
                COALESCE(tp.total_price, 0) * COALESCE(COUNT(o.id) * (op.commission_rate / 100), 0) AS revenue_foreach_package
            FROM orders o
            INNER JOIN order_pts op ON op.order_id = o.id
            LEFT JOIN employees emp ON emp.id = op.employee_id
            LEFT JOIN tableprices tp ON tp.id = o.table_price_id
            WHERE o.order_type IN (1, 2)
                AND o.tenant_id = @TenantId
                AND o.order_date BETWEEN @StartDate AND @EndDate
                AND op.employee_id = @IdHlv
            GROUP BY
                CONCAT(YEAR(o.order_date), '-Q', QUARTER(o.order_date)),
                COALESCE(CONCAT(emp.first_name, ' ', emp.last_name), 'Unknown'),
                op.employee_id,
                tp.id
            ORDER BY CONCAT(YEAR(o.order_date), '-Q', QUARTER(o.order_date))";

        /* Execute query */
        var result = (await _dbConnection.QueryAsync<ReportRevenueHlvReverseResponse>(
            new CommandDefinition(
                commandText: query,
                parameters: parameters,
                cancellationToken: cancellationToken
            ))).AsList();

        return new CustomReportResponse<List<ReportRevenueHlvReverseResponse>>
        {
            status = 200,
            message = result.Any() ? "Get report revenue by HLV successfully" : "No data found for the specified HLV and period",
            data = result.Any() ? result : new List<ReportRevenueHlvReverseResponse>()
        };
    }

    public async Task<CustomReturnDataExcel<List<ReportRevenueHlvReverseResponse>>> ReportRevenueByHLVReverseExcelRepositoriesAsync(
       string topic,
       string by_month_or_quarter, /* 2025-07 or 2025-Q1 */
       int id_hlv, /* Mã HLV để lọc */
       CancellationToken cancellationToken)
    {
        /* Check tenant ID */
        var tenantId = await _tenantProvider.GetTenantIdAsync(cancellationToken);
        var tenant_code = await _tenantProvider.ExcuteGetTenantCode(tenantId, cancellationToken);
        /* Validate inputs */
        if (string.IsNullOrWhiteSpace(by_month_or_quarter))
        {
            throw new BadRequestException("by_month_or_quarter cannot be empty");
        }

        if (id_hlv <= 0)
        {
            throw new BadRequestException("id_hlv must be a positive integer");
        }

        /* Parse by_month_or_quarter */
        DateTime startDate, endDate;
        bool isMonthly = by_month_or_quarter.Contains("-Q") ? false : true;

        if (isMonthly)
        {
            if (!Regex.IsMatch(by_month_or_quarter, @"^\d{4}-\d{2}$"))
            {
                throw new BadRequestException("by_month_or_quarter must be in format YYYY-MM (e.g., 2025-07)");
            }

            if (!DateTime.TryParseExact(by_month_or_quarter, "yyyy-MM", CultureInfo.InvariantCulture, DateTimeStyles.None, out startDate))
            {
                throw new BadRequestException("Invalid by_month_or_quarter format");
            }

            endDate = startDate.AddMonths(1).AddDays(-1);
        }
        else
        {
            if (!Regex.IsMatch(by_month_or_quarter, @"^\d{4}-Q[1-4]$"))
            {
                throw new BadRequestException("by_month_or_quarter must be in format YYYY-QN (e.g., 2025-Q1)");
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

        /* Build query */
        string query = isMonthly
            ? @"
            SELECT 
                DATE_FORMAT(o.order_date, '%Y-%m') AS month_and_quarter,
                COALESCE(CONCAT(emp.first_name, ' ', emp.last_name), 'Unknown') AS name_hlv,
                op.employee_id AS id_hlv,
                COALESCE(tp.name, 'Unknown') AS package_service_name,
                COALESCE(COUNT(o.id) * (op.commission_rate / 100), 0) AS number_package_sell,
                COALESCE(tp.total_price, 0) AS package_price,
                COALESCE(SUM(o.total_order * (op.commission_rate / 100)), 0) AS revenue_actual,
                COALESCE(tp.total_price, 0) * COALESCE(COUNT(o.id) * (op.commission_rate / 100), 0) AS revenue_foreach_package
            FROM orders o
            INNER JOIN order_pts op ON op.order_id = o.id
            LEFT JOIN employees emp ON emp.id = op.employee_id
            LEFT JOIN tableprices tp ON tp.id = o.table_price_id
            WHERE o.order_type IN (1, 2)
                AND o.tenant_id = @TenantId
                AND o.order_date BETWEEN @StartDate AND @EndDate
                AND op.employee_id = @IdHlv
            GROUP BY
                DATE_FORMAT(o.order_date, '%Y-%m'),
                COALESCE(CONCAT(emp.first_name, ' ', emp.last_name), 'Unknown'),
                op.employee_id,
                tp.id
            ORDER BY DATE_FORMAT(o.order_date, '%Y-%m')"
            : @"
            SELECT 
                CONCAT(YEAR(o.order_date), '-Q', QUARTER(o.order_date)) AS month_and_quarter,
                COALESCE(CONCAT(emp.first_name, ' ', emp.last_name), 'Unknown') AS name_hlv,
                op.employee_id AS id_hlv,
                COALESCE(tp.name, 'Unknown') AS package_service_name,
                COALESCE(COUNT(o.id) * (op.commission_rate / 100), 0) AS number_package_sell,
                COALESCE(tp.total_price, 0) AS package_price,
                COALESCE(SUM(o.total_order * (op.commission_rate / 100)), 0) AS revenue_actual,
                COALESCE(tp.total_price, 0) * COALESCE(COUNT(o.id) * (op.commission_rate / 100), 0) AS revenue_foreach_package
            FROM orders o
            INNER JOIN order_pts op ON op.order_id = o.id
            LEFT JOIN employees emp ON emp.id = op.employee_id
            LEFT JOIN tableprices tp ON tp.id = o.table_price_id
            WHERE o.order_type IN (1, 2)
                AND o.tenant_id = @TenantId
                AND o.order_date BETWEEN @StartDate AND @EndDate
                AND op.employee_id = @IdHlv
            GROUP BY
                CONCAT(YEAR(o.order_date), '-Q', QUARTER(o.order_date)),
                COALESCE(CONCAT(emp.first_name, ' ', emp.last_name), 'Unknown'),
                op.employee_id,
                tp.id
            ORDER BY CONCAT(YEAR(o.order_date), '-Q', QUARTER(o.order_date))";

        /* Execute query */
        var result = (await _dbConnection.QueryAsync<ReportRevenueHlvReverseResponse>(
            new CommandDefinition(
                commandText: query,
                parameters: parameters,
                cancellationToken: cancellationToken
            ))).AsList();

        var fileName = $"Report_revenue_hlv_reverse_{DateTime.UtcNow.Ticks}.xlsx";
        var filePath = tenant_code + "/excel/exports/" + fileName;
        return new CustomReturnDataExcel<List<ReportRevenueHlvReverseResponse>>
        {
            config = new Configs
            {
                template_file = "BRD_BA_bao_cao_doanh_thu_hlv_reverse.xlsx",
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
                report_name = "BÁO CÁO DOANH THU HLV TRUY XUẤT NGƯỢC",
                start_date = startDate.ToString("yyyy-MM-dd"),
                end_date = endDate.ToString("yyyy-MM-dd"),
            },
            data = result
        };

    }
    #endregion
}
