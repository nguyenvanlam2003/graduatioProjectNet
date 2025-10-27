using System.Data;
using System.Globalization;
using System.Text.RegularExpressions;
using Dapper;
using GolfService.Application.Common.Dtos.Reports.RatioNewRenew;
using GolfService.Application.Common.Dtos.Reports.ReportRevenueFromHlv;
using GolfService.Application.Common.Dtos.Reports.ReportRevenueService;
using GolfService.Application.Common.Interfaces.Report;
using GolfService.Application.Helper.Common;
using GolfService.Share.Handler;
using static MassTransit.ValidationResultExtensions;

namespace GolfService.Infrastructure.Persistence.Repositories.Report
{
    public class RatioNewRenewRepositories : IRatioNewRenewRepositories
    {
        private readonly IDbConnection _dbConnection;
        private readonly TenantProvider _tenantProvider;
        public RatioNewRenewRepositories(IDbConnection dbConnection, TenantProvider tenantProvider)
        {
            _dbConnection = dbConnection;
            _tenantProvider = tenantProvider;
        }

        #region report proportion new renew
        public async Task<CustomReportResponse<List<ReportProportionNewRenewDto>>> GetListNewRenewAsync(
        int year,
        int by_month_or_precious, /* 1: tháng, 2: quý */
        List<int>? employeeIds,
        int? type_package, /* 1 new, 2 renew */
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

            // Validate type_package if provided
            if (type_package.HasValue && type_package.Value != 1 && type_package.Value != 2)
            {
                throw new BadRequestException("type_package must be 1 (new) or 2 (renew)");
            }

            /* Calculate date range */
            var currentMonth = DateTime.Now.Month; // 7 (July 2025)
            var currentQuarter = (currentMonth - 1) / 3 + 1; // Quarter 3
            var startDate = new DateTime(year, 1, 1); // 2025-01-01
            var endDate = by_month_or_precious == 1
                ? new DateTime(year, currentMonth, DateTime.DaysInMonth(year, currentMonth)) // 2025-07-31
                : new DateTime(year, currentQuarter * 3, DateTime.DaysInMonth(year, currentQuarter * 3)); // 2025-09-30

            /* Base query parameters */
            var parameters = new
            {
                TenantId = tenantId,
                StartDate = startDate,
                EndDate = endDate,
                EmployeeIds = employeeIds,
                TypePackage = type_package
            };

            string query;
            if (by_month_or_precious == 1)
            {
                query = @"
            SELECT 
                DATE_FORMAT(o.order_date, '%Y-%m') AS month_year,
                emp.id AS id_hlv,
                COALESCE(CONCAT(emp.first_name, ' ', emp.last_name), '') AS name_hlv,
                CASE o.order_status WHEN 1 THEN 'new' WHEN 2 THEN 'renew' END AS type_package,
                COALESCE(COUNT(o.table_price_id), 0) AS total_number_package,
                COALESCE(SUM(o.total_order * (op.commission_rate / 100)), 0) AS total_revenue,
                COALESCE(
                    (COUNT(o.table_price_id) * 100.0) / 
                    NULLIF(SUM(COUNT(o.table_price_id)) OVER (PARTITION BY DATE_FORMAT(o.order_date, '%Y-%m'), emp.id), 0),
                    0
                ) AS proportion
            FROM orders o
            INNER JOIN order_pts op ON op.order_id = o.id
            LEFT JOIN employees emp ON emp.id = op.employee_id
            WHERE o.order_status IN (1, 2) 
                AND o.tenant_id = @TenantId
                AND o.order_date BETWEEN @StartDate AND @EndDate
                {0}
                {1}
            GROUP BY 
                DATE_FORMAT(o.order_date, '%Y-%m'),
                emp.id,
                o.order_status
            ORDER BY 
                DATE_FORMAT(o.order_date, '%Y-%m'),
                name_hlv,
                type_package";
            }
            else
            {
                query = @"
            SELECT 
                CONCAT(YEAR(o.order_date), '-Q', QUARTER(o.order_date)) AS month_year,
                emp.id AS id_hlv,
                COALESCE(CONCAT(emp.first_name, ' ', emp.last_name), '') AS name_hlv,
                CASE o.order_status WHEN 1 THEN 'new' WHEN 2 THEN 'renew' END AS type_package,
                COALESCE(COUNT(o.table_price_id), 0) AS total_number_package,
                COALESCE(SUM(o.total_order * (op.commission_rate / 100)), 0) AS total_revenue,
                COALESCE(
                    (COUNT(o.table_price_id) * 100.0) / 
                    NULLIF(SUM(COUNT(o.table_price_id)) OVER (PARTITION BY YEAR(o.order_date), QUARTER(o.order_date), emp.id), 0),
                    0
                ) AS proportion
            FROM orders o
            INNER JOIN order_pts op ON op.order_id = o.id
            LEFT JOIN employees emp ON emp.id = op.employee_id
            WHERE o.order_status IN (1, 2) 
                AND o.tenant_id = @TenantId
                AND o.order_date BETWEEN @StartDate AND @EndDate
                {0}
                {1}
            GROUP BY 
                YEAR(o.order_date),
                QUARTER(o.order_date),
                emp.id,
                o.order_status
            ORDER BY 
                YEAR(o.order_date),
                QUARTER(o.order_date),
                name_hlv,
                type_package";
            }

            /* Apply employee filter */
            var employeeFilter = employeeIds != null && employeeIds.Any()
                ? "AND emp.id IN @EmployeeIds"
                : "";

            /* Apply type_package filter */
            var typePackageFilter = type_package.HasValue
                ? "AND o.order_status = @TypePackage"
                : "";

            query = string.Format(query, employeeFilter, typePackageFilter);

            /* Execute query */
            var result = (await _dbConnection.QueryAsync<ReportProportionNewRenewDto>(
                new CommandDefinition(
                    commandText: query,
                    parameters: parameters,
                    cancellationToken: cancellationToken
                ))).AsList();

            return new CustomReportResponse<List<ReportProportionNewRenewDto>>
            {
                status = 200,
                message = result.Any() ? "Get report proportion new-renew successfully" : "No data found for the specified parameters",
                data = result.Any() ? result : new List<ReportProportionNewRenewDto>()
            };
        }
        public async Task<CustomReturnDataExcel<List<ReportProportionNewRenewDto>>> ReportProportionNewRenewExportExcelAsync(
            string topic,
            int year,
            int by_month_or_precious,/* 1: tháng, 2: quý */
            List<int>? employeeIds,
            int? type_package, /*1 new, 2 renew*/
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

            // Validate type_package if provided
            if (type_package.HasValue && type_package.Value != 1 && type_package.Value != 2)
            {
                throw new BadRequestException("type_package must be 1 (new) or 2 (renew)");
            }

            /* Calculate date range */
            var currentMonth = DateTime.Now.Month; // 7 (July 2025)
            var currentQuarter = (currentMonth - 1) / 3 + 1; // Quarter 3
            var startDate = new DateTime(year, 1, 1); // 2025-01-01
            var endDate = by_month_or_precious == 1
                ? new DateTime(year, currentMonth, DateTime.DaysInMonth(year, currentMonth)) // 2025-07-31
                : new DateTime(year, currentQuarter * 3, DateTime.DaysInMonth(year, currentQuarter * 3)); // 2025-09-30

            /* Base query parameters */
            var parameters = new
            {
                TenantId = tenantId,
                StartDate = startDate,
                EndDate = endDate,
                EmployeeIds = employeeIds,
                TypePackage = type_package
            };

            string query;
            if (by_month_or_precious == 1)
            {
                query = @"
            SELECT 
                DATE_FORMAT(o.order_date, '%Y-%m') AS month_year,
                emp.id AS id_hlv,
                COALESCE(CONCAT(emp.first_name, ' ', emp.last_name), '') AS name_hlv,
                CASE o.order_status WHEN 1 THEN 'new' WHEN 2 THEN 'renew' END AS type_package,
                COALESCE(COUNT(o.table_price_id), 0) AS total_number_package,
                COALESCE(SUM(o.total_order * (op.commission_rate / 100)), 0) AS total_revenue,
                COALESCE(
                    (COUNT(o.table_price_id) * 100.0) / 
                    NULLIF(SUM(COUNT(o.table_price_id)) OVER (PARTITION BY DATE_FORMAT(o.order_date, '%Y-%m'), emp.id), 0),
                    0
                ) AS proportion
            FROM orders o
            INNER JOIN order_pts op ON op.order_id = o.id
            LEFT JOIN employees emp ON emp.id = op.employee_id
            WHERE o.order_status IN (1, 2) 
                AND o.tenant_id = @TenantId
                AND o.order_date BETWEEN @StartDate AND @EndDate
                {0}
                {1}
            GROUP BY 
                DATE_FORMAT(o.order_date, '%Y-%m'),
                emp.id,
                o.order_status
            ORDER BY 
                DATE_FORMAT(o.order_date, '%Y-%m'),
                name_hlv,
                type_package";
            }
            else
            {
                query = @"
            SELECT 
                CONCAT(YEAR(o.order_date), '-Q', QUARTER(o.order_date)) AS month_year,
                emp.id AS id_hlv,
                COALESCE(CONCAT(emp.first_name, ' ', emp.last_name), '') AS name_hlv,
                CASE o.order_status WHEN 1 THEN 'new' WHEN 2 THEN 'renew' END AS type_package,
                COALESCE(COUNT(o.table_price_id), 0) AS total_number_package,
                COALESCE(SUM(o.total_order * (op.commission_rate / 100)), 0) AS total_revenue,
                COALESCE(
                    (COUNT(o.table_price_id) * 100.0) / 
                    NULLIF(SUM(COUNT(o.table_price_id)) OVER (PARTITION BY YEAR(o.order_date), QUARTER(o.order_date), emp.id), 0),
                    0
                ) AS proportion
            FROM orders o
            INNER JOIN order_pts op ON op.order_id = o.id
            LEFT JOIN employees emp ON emp.id = op.employee_id
            WHERE o.order_status IN (1, 2) 
                AND o.tenant_id = @TenantId
                AND o.order_date BETWEEN @StartDate AND @EndDate
                {0}
                {1}
            GROUP BY 
                YEAR(o.order_date),
                QUARTER(o.order_date),
                emp.id,
                o.order_status
            ORDER BY 
                YEAR(o.order_date),
                QUARTER(o.order_date),
                name_hlv,
                type_package";
            }

            /* Apply employee filter */
            var employeeFilter = employeeIds != null && employeeIds.Any()
                ? "AND emp.id IN @EmployeeIds"
                : "";

            /* Apply type_package filter */
            var typePackageFilter = type_package.HasValue
                ? "AND o.order_status = @TypePackage"
                : "";

            query = string.Format(query, employeeFilter, typePackageFilter);

            /* Execute query */
            var result = (await _dbConnection.QueryAsync<ReportProportionNewRenewDto>(
                new CommandDefinition(
                    commandText: query,
                    parameters: parameters,
                    cancellationToken: cancellationToken
                ))).AsList();

            var fileName = $"Report_proportion_new_renew_{DateTime.UtcNow.Ticks}.xlsx";
            var filePath = tenant_code + "/excel/exports/" + fileName;
            return new CustomReturnDataExcel<List<ReportProportionNewRenewDto>>
            {
                config = new Configs
                {
                    template_file = "BRD_BA_bao_cao_proportion_new_renew.xlsx",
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
                    report_name = "BÁO CÁO TỶ LỆ NEW RENEW",
                    start_date = startDate.ToString("yyyy-MM-dd"),
                    end_date = endDate.ToString("yyyy-MM-dd"),
                },
                data = result
            };
        }
        #endregion

        #region report portion new renew reverse
        public async Task<CustomReportResponse<List<ReportProportionNewRenewReverseDto>>> ReportProportionReverseAsync(
            int id_hlv,
            string by_month_or_quarter,
            string type_package, /*new, renew*/
            CancellationToken cancellationToken)
        {
            /* Check tenant id */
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

            if (!string.IsNullOrEmpty(type_package) && type_package != "new" && type_package != "renew")
            {
                throw new BadRequestException("type_package must be 'new' or 'renew'");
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

            /* Map type_package to order_status */
            int? orderStatus = null;
            if (!string.IsNullOrEmpty(type_package))
            {
                orderStatus = type_package == "new" ? 1 : 2;
            }

            /* Base query parameters */
            var parameters = new
            {
                TenantId = tenantId,
                StartDate = startDate,
                EndDate = endDate,
                IdHlv = id_hlv,
                OrderStatus = orderStatus
            };

            string query = isMonthly ?
                @"
                    SELECT
                        DATE_FORMAT(o.order_date, '%Y-%m') AS month_year,
                        emp.id AS id_hlv,
                        COALESCE(CONCAT(emp.first_name, ' ', emp.last_name), '') AS name_hlv,
                        m.full_name AS name_member,
                        tp.name AS package_lesson,
                        CASE o.order_status WHEN 1 THEN 'new' WHEN 2 THEN 're_new' END AS type_package
                    FROM orders o
                    INNER JOIN order_pts op ON op.order_id = o.id
                    LEFT JOIN employees emp ON emp.id = op.employee_id
                    LEFT JOIN members m ON m.id = o.member_id
                    LEFT JOIN tableprices tp ON tp.id = o.table_price_id
                    WHERE o.tenant_id = @TenantId
                        AND o.order_status IN (1, 2)
                        AND o.order_date BETWEEN @StartDate AND @EndDate
                        AND emp.id = @IdHlv
                        AND (@OrderStatus IS NULL OR o.order_status = @OrderStatus)
                    GROUP BY 
                        DATE_FORMAT(o.order_date, '%Y-%m'),
                        m.id,
                        tp.id,
                        emp.id,
                        o.order_status
                    ORDER BY 
                        DATE_FORMAT(o.order_date, '%Y-%m')"
                :
                @"
                    SELECT
                        CONCAT(YEAR(o.order_date), '-Q', QUARTER(o.order_date)) AS month_year,
                        emp.id AS id_hlv,
                        COALESCE(CONCAT(emp.first_name, ' ', emp.last_name), '') AS name_hlv,
                        m.full_name AS name_member,
                        tp.name AS package_lesson,
                        CASE o.order_status WHEN 1 THEN 'new' WHEN 2 THEN 're_new' END AS type_package
                    FROM orders o
                    INNER JOIN order_pts op ON op.order_id = o.id
                    LEFT JOIN employees emp ON emp.id = op.employee_id
                    LEFT JOIN members m ON m.id = o.member_id
                    LEFT JOIN tableprices tp ON tp.id = o.table_price_id
                    WHERE o.tenant_id = @TenantId
                        AND o.order_status IN (1, 2)
                        AND o.order_date BETWEEN @StartDate AND @EndDate
                        AND emp.id = @IdHlv
                        AND (@OrderStatus IS NULL OR o.order_status = @OrderStatus)
                    GROUP BY 
                        YEAR(o.order_date),
                        QUARTER(o.order_date),
                        m.id,
                        tp.id,
                        emp.id,
                        o.order_status
                    ORDER BY 
                        YEAR(o.order_date),
                        QUARTER(o.order_date)";

            /* Execute query */
            var result = (await _dbConnection.QueryAsync<ReportProportionNewRenewReverseDto>(
                new CommandDefinition(
                    commandText: query,
                    parameters: parameters,
                    cancellationToken: cancellationToken
                ))).AsList();

            return new CustomReportResponse<List<ReportProportionNewRenewReverseDto>>
            {
                status = 200,
                message = result.Any() ? "Get report proportion" : "No data found for the specified HLV and period",
                data = result.Any() ? result : new List<ReportProportionNewRenewReverseDto>()
            };
        }

        public async Task<CustomReturnDataExcel<List<ReportProportionNewRenewReverseDto>>> ReportProportionNewRenewReverseExportExcelAsync(
            string topic,
            int id_hlv,
            string by_month_or_quarter,
            string type_package, /*new, renew*/
            CancellationToken cancellationToken)
        {
            /* Check tenant id */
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

            if (!string.IsNullOrEmpty(type_package) && type_package != "new" && type_package != "renew")
            {
                throw new BadRequestException("type_package must be 'new' or 'renew'");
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

            /* Map type_package to order_status */
            int? orderStatus = null;
            if (!string.IsNullOrEmpty(type_package))
            {
                orderStatus = type_package == "new" ? 1 : 2;
            }

            /* Base query parameters */
            var parameters = new
            {
                TenantId = tenantId,
                StartDate = startDate,
                EndDate = endDate,
                IdHlv = id_hlv,
                OrderStatus = orderStatus
            };

            string query = isMonthly ?
                @"
                    SELECT
                        DATE_FORMAT(o.order_date, '%Y-%m') AS month_year,
                        emp.id AS id_hlv,
                        COALESCE(CONCAT(emp.first_name, ' ', emp.last_name), '') AS name_hlv,
                        m.full_name AS name_member,
                        tp.name AS package_lesson,
                        CASE o.order_status WHEN 1 THEN 'new' WHEN 2 THEN 're_new' END AS type_package
                    FROM orders o
                    INNER JOIN order_pts op ON op.order_id = o.id
                    LEFT JOIN employees emp ON emp.id = op.employee_id
                    LEFT JOIN members m ON m.id = o.member_id
                    LEFT JOIN tableprices tp ON tp.id = o.table_price_id
                    WHERE o.tenant_id = @TenantId
                        AND o.order_status IN (1, 2)
                        AND o.order_date BETWEEN @StartDate AND @EndDate
                        AND emp.id = @IdHlv
                        AND (@OrderStatus IS NULL OR o.order_status = @OrderStatus)
                    GROUP BY 
                        DATE_FORMAT(o.order_date, '%Y-%m'),
                        m.id,
                        tp.id,
                        emp.id,
                        o.order_status
                    ORDER BY 
                        DATE_FORMAT(o.order_date, '%Y-%m')"
                :
                @"
                    SELECT
                        CONCAT(YEAR(o.order_date), '-Q', QUARTER(o.order_date)) AS month_year,
                        emp.id AS id_hlv,
                        COALESCE(CONCAT(emp.first_name, ' ', emp.last_name), '') AS name_hlv,
                        m.full_name AS name_member,
                        tp.name AS package_lesson,
                        CASE o.order_status WHEN 1 THEN 'new' WHEN 2 THEN 're_new' END AS type_package
                    FROM orders o
                    INNER JOIN order_pts op ON op.order_id = o.id
                    LEFT JOIN employees emp ON emp.id = op.employee_id
                    LEFT JOIN members m ON m.id = o.member_id
                    LEFT JOIN tableprices tp ON tp.id = o.table_price_id
                    WHERE o.tenant_id = @TenantId
                        AND o.order_status IN (1, 2)
                        AND o.order_date BETWEEN @StartDate AND @EndDate
                        AND emp.id = @IdHlv
                        AND (@OrderStatus IS NULL OR o.order_status = @OrderStatus)
                    GROUP BY 
                        YEAR(o.order_date),
                        QUARTER(o.order_date),
                        m.id,
                        tp.id,
                        emp.id,
                        o.order_status
                    ORDER BY 
                        YEAR(o.order_date),
                        QUARTER(o.order_date)";

            /* Execute query */
            var result = (await _dbConnection.QueryAsync<ReportProportionNewRenewReverseDto>(
                new CommandDefinition(
                    commandText: query,
                    parameters: parameters,
                    cancellationToken: cancellationToken
                ))).AsList();

            var fileName = $"Report_proportion_new_renew_{DateTime.UtcNow.Ticks}.xlsx";
            var filePath = tenant_code + "/excel/exports/" + fileName;
            return new CustomReturnDataExcel<List<ReportProportionNewRenewReverseDto>>
            {
                config = new Configs
                {
                    template_file = "BRD_BA_bao_cao_proportion_new_renew_reverse.xlsx",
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
                    report_name = "BÁO CÁO TỶ LỆ NEW RENEW TRUY XUẤT NGƯỢC",
                    start_date = startDate.ToString("yyyy-MM-dd"),
                    end_date = endDate.ToString("yyyy-MM-dd"),
                },
                data = result
            };
        }
        #endregion
    }
}
