using System.Data;
using GolfService.Application.Common.Dtos.Reports.ReportEfficiencyLessonEachHlv;
using GolfService.Application.Common.Interfaces.Reports;
using GolfService.Application.Helper.Common;
using GolfService.Share.Handler;
using Dapper;
using GolfService.Application.Common.Dtos.Reports.ReportRevenueService;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace GolfService.Infrastructure.Persistence.Repositories.Reports
{
    public class ReportEfficiencyLessonEachHlvRepository : IReportEfficiencyLessonEachHlvRepositories
    {
        private readonly IDbConnection _dbConnection;
        private readonly TenantProvider _tenantProvider;

        public ReportEfficiencyLessonEachHlvRepository(IDbConnection dbConnection, TenantProvider tenantProvider)
        {
            _dbConnection = dbConnection;
            _tenantProvider = tenantProvider;
        }

        public async Task<MethodCommon.ResponseData<List<ReportEfficiencyLessonEachHlvDtos>>> ReportEfficiencyLessonEachHlv(
        int year,
        int by_month_or_precious,
        List<int>? employeee_ids,
        int page,
        int page_limit,
        CancellationToken cancellationToken)
        {
            /* Check tenant ID */
            var tenantId = await _tenantProvider.GetTenantIdAsync(cancellationToken);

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

            /* Use DynamicParameters instead of anonymous object */
            var parameters = new DynamicParameters();
            parameters.Add("TenantId", tenantId);
            parameters.Add("StartDate", startDate);
            parameters.Add("EndDate", endDate);
            parameters.Add("Offset", (page - 1) * page_limit);
            parameters.Add("PageLimit", page_limit);

            /* Build WHERE condition for employee filter */
            string employeeFilter = "";
            if (employeee_ids != null && employeee_ids.Any())
            {
                employeeFilter = "AND gd.employee_id IN @EmployeeIds";
                parameters.Add("EmployeeIds", employeee_ids);
            }

            /* Build query */
            string query;
            if (by_month_or_precious == 1)
            {
                query = $@"
            SELECT 
                DATE_FORMAT(o.order_date, '%Y-%m') AS month_year,
                gd.employee_id AS id_HLV,
                CONCAT(emp.first_name, ' ', emp.last_name) AS name_HLV,
                COALESCE((
                    SELECT COUNT(gd2.order_id)
                    FROM orders o2
                    INNER JOIN gym_daily gd2 ON gd2.order_id = o2.id
                    WHERE o2.tenant_id = @TenantId
                    AND o2.order_date BETWEEN @StartDate AND @EndDate
                    AND o2.order_type = 0
                    AND gd2.employee_id = gd.employee_id
                ), 0) AS number_teach_member,
                COALESCE((
                    SELECT COUNT(gd2.order_id)
                    FROM orders o2
                    INNER JOIN gym_daily gd2 ON gd2.order_id = o2.id
                    WHERE o2.tenant_id = @TenantId
                    AND o2.order_date BETWEEN @StartDate AND @EndDate
                    AND o2.order_type = 2
                    AND gd2.employee_id = gd.employee_id
                ), 0) AS number_teach_class,
                COALESCE((
                    SELECT COUNT(gd2.order_id)
                    FROM orders o2
                    INNER JOIN gym_daily gd2 ON gd2.order_id = o2.id
                    WHERE o2.tenant_id = @TenantId
                    AND o2.order_date BETWEEN @StartDate AND @EndDate
                    AND o2.order_type IN (0, 2)
                    AND gd2.employee_id = gd.employee_id
                ), 0) AS total_number_teach,
                COALESCE((
                    SELECT COUNT(DISTINCT o2.member_id)
                    FROM orders o2
                    INNER JOIN gym_daily gd2 ON gd2.order_id = o2.id
                    WHERE o2.tenant_id = @TenantId
                    AND o2.order_date < DATE_FORMAT(o.order_date, '%Y-%m-01')
                    AND o2.order_type IN (1, 2)
                    AND gd2.employee_id = gd.employee_id
                ), 0) AS number_member_old,
                COALESCE((
                    SELECT COUNT(DISTINCT o2.member_id)
                    FROM orders o2
                    INNER JOIN gym_daily gd2 ON gd2.order_id = o2.id
                    WHERE o2.tenant_id = @TenantId
                    AND o2.order_date BETWEEN DATE_FORMAT(o.order_date, '%Y-%m-01') AND LAST_DAY(o.order_date)
                    AND o2.order_type IN (1, 2)
                    AND gd2.employee_id = gd.employee_id
                    AND o2.member_id NOT IN (
                        SELECT DISTINCT o3.member_id
                        FROM orders o3
                        INNER JOIN gym_daily gd3 ON gd3.order_id = o3.id
                        WHERE o3.tenant_id = @TenantId
                        AND o3.order_date < DATE_FORMAT(o.order_date, '%Y-%m-01')
                        AND o3.order_type IN (1, 2)
                        AND gd3.employee_id = gd.employee_id
                    )
                ), 0) AS number_member_new,
                COALESCE((
                    CASE 
                        WHEN (COALESCE((
                            SELECT COUNT(DISTINCT o2.member_id)
                            FROM orders o2
                            INNER JOIN gym_daily gd2 ON gd2.order_id = o2.id
                            WHERE o2.tenant_id = @TenantId
                            AND o2.order_date < DATE_FORMAT(o.order_date, '%Y-%m-01')
                            AND o2.order_type IN (1, 2)
                            AND gd2.employee_id = gd.employee_id
                        ), 0) + COALESCE((
                            SELECT COUNT(DISTINCT o2.member_id)
                            FROM orders o2
                            INNER JOIN gym_daily gd2 ON gd2.order_id = o2.id
                            WHERE o2.tenant_id = @TenantId
                            AND o2.order_date BETWEEN DATE_FORMAT(o.order_date, '%Y-%m-01') AND LAST_DAY(o.order_date)
                            AND o2.order_type IN (1, 2)
                            AND gd2.employee_id = gd.employee_id
                            AND o2.member_id NOT IN (
                                SELECT DISTINCT o3.member_id
                                FROM orders o3
                                INNER JOIN gym_daily gd3 ON gd3.order_id = o3.id
                                WHERE o3.tenant_id = @TenantId
                                AND o3.order_date < DATE_FORMAT(o.order_date, '%Y-%m-01')
                                AND o3.order_type IN (1, 2)
                                AND gd3.employee_id = gd.employee_id
                            )
                        ), 0)) = 0 THEN '0%'
                        ELSE CONCAT(
                            ROUND(
                                COALESCE((
                                    SELECT COUNT(DISTINCT o2.member_id)
                                    FROM orders o2
                                    INNER JOIN gym_daily gd2 ON gd2.order_id = o2.id
                                    WHERE o2.tenant_id = @TenantId
                                    AND o2.order_date < DATE_FORMAT(o.order_date, '%Y-%m-01')
                                    AND o2.order_type IN (1, 2)
                                    AND gd2.employee_id = gd.employee_id
                                ), 0) / (
                                    COALESCE((
                                        SELECT COUNT(DISTINCT o2.member_id)
                                        FROM orders o2
                                        INNER JOIN gym_daily gd2 ON gd2.order_id = o2.id
                                        WHERE o2.tenant_id = @TenantId
                                        AND o2.order_date < DATE_FORMAT(o.order_date, '%Y-%m-01')
                                        AND o2.order_type IN (1, 2)
                                        AND gd2.employee_id = gd.employee_id
                                    ), 0) + COALESCE((
                                        SELECT COUNT(DISTINCT o2.member_id)
                                        FROM orders o2
                                        INNER JOIN gym_daily gd2 ON gd2.order_id = o2.id
                                        WHERE o2.tenant_id = @TenantId
                                        AND o2.order_date BETWEEN DATE_FORMAT(o.order_date, '%Y-%m-01') AND LAST_DAY(o.order_date)
                                        AND o2.order_type IN (1, 2)
                                        AND gd2.employee_id = gd.employee_id
                                        AND o2.member_id NOT IN (
                                            SELECT DISTINCT o3.member_id
                                            FROM orders o3
                                            INNER JOIN gym_daily gd3 ON gd3.order_id = o3.id
                                            WHERE o3.tenant_id = @TenantId
                                            AND o3.order_date < DATE_FORMAT(o.order_date, '%Y-%m-01')
                                            AND o3.order_type IN (1, 2)
                                            AND gd3.employee_id = gd.employee_id
                                        )
                                    ), 0)
                                ) * 100, 2
                            ), '%'
                        )
                    END
                ), '0%') AS proportion_continue_study
            FROM orders o
            INNER JOIN gym_daily gd ON gd.order_id = o.id
            INNER JOIN employees emp ON emp.id = gd.employee_id
            WHERE o.tenant_id = @TenantId
            AND o.order_date BETWEEN @StartDate AND @EndDate
            AND o.order_type = 1
            {employeeFilter}
            GROUP BY DATE_FORMAT(o.order_date, '%Y-%m'), gd.employee_id, CONCAT(emp.first_name, ' ', emp.last_name)
            ORDER BY DATE_FORMAT(o.order_date, '%Y-%m'), gd.employee_id
            LIMIT @PageLimit OFFSET @Offset;

            SELECT COUNT(DISTINCT CONCAT(DATE_FORMAT(o.order_date, '%Y-%m'), gd.employee_id)) as total
            FROM orders o
            INNER JOIN gym_daily gd ON gd.order_id = o.id
            WHERE o.tenant_id = @TenantId
            AND o.order_date BETWEEN @StartDate AND @EndDate
            AND o.order_type = 1
            {employeeFilter};
        ";
            }
            else
            {
                query = $@"
            SELECT 
                CONCAT(YEAR(o.order_date), '-Q', QUARTER(o.order_date)) AS month_year,
                gd.employee_id AS id_HLV,
                CONCAT(emp.first_name, ' ', emp.last_name) AS name_HLV,
                COALESCE((
                    SELECT COUNT(gd2.order_id)
                    FROM orders o2
                    INNER JOIN gym_daily gd2 ON gd2.order_id = o2.id
                    WHERE o2.tenant_id = @TenantId
                    AND o2.order_date BETWEEN @StartDate AND @EndDate
                    AND o2.order_type = 0
                    AND gd2.employee_id = gd.employee_id
                ), 0) AS number_teach_member,
                COALESCE((
                    SELECT COUNT(gd2.order_id)
                    FROM orders o2
                    INNER JOIN gym_daily gd2 ON gd2.order_id = o2.id
                    WHERE o2.tenant_id = @TenantId
                    AND o2.order_date BETWEEN @StartDate AND @EndDate
                    AND o2.order_type = 2
                    AND gd2.employee_id = gd.employee_id
                ), 0) AS number_teach_class,
                COALESCE((
                    SELECT COUNT(gd2.order_id)
                    FROM orders o2
                    INNER JOIN gym_daily gd2 ON gd2.order_id = o2.id
                    WHERE o2.tenant_id = @TenantId
                    AND o2.order_date BETWEEN @StartDate AND @EndDate
                    AND o2.order_type IN (0, 2)
                    AND gd2.employee_id = gd.employee_id
                ), 0) AS total_number_teach,
                COALESCE((
                    SELECT COUNT(DISTINCT o2.member_id)
                    FROM orders o2
                    INNER JOIN gym_daily gd2 ON gd2.order_id = o2.id
                    WHERE o2.tenant_id = @TenantId
                    AND o2.order_date < DATE_SUB(DATE_FORMAT(@StartDate, '%Y-%m-01'), INTERVAL 1 QUARTER)
                    AND o2.order_type IN (1, 2)
                    AND gd2.employee_id = gd.employee_id
                ), 0) AS number_member_old,
                COALESCE((
                    SELECT COUNT(DISTINCT o2.member_id)
                    FROM orders o2
                    INNER JOIN gym_daily gd2 ON gd2.order_id = o2.id
                    WHERE o2.tenant_id = @TenantId
                    AND o2.order_date BETWEEN @StartDate AND @EndDate
                    AND o2.order_type IN (1, 2)
                    AND gd2.employee_id = gd.employee_id
                    AND o2.member_id NOT IN (
                        SELECT DISTINCT o3.member_id
                        FROM orders o3
                        INNER JOIN gym_daily gd3 ON gd3.order_id = o3.id
                        WHERE o3.tenant_id = @TenantId
                        AND o3.order_date < DATE_SUB(DATE_FORMAT(@StartDate, '%Y-%m-01'), INTERVAL 1 QUARTER)
                        AND o3.order_type IN (1, 2)
                        AND gd3.employee_id = gd.employee_id
                    )
                ), 0) AS number_member_new,
                COALESCE((
                    CASE 
                        WHEN (COALESCE((
                            SELECT COUNT(DISTINCT o2.member_id)
                            FROM orders o2
                            INNER JOIN gym_daily gd2 ON gd2.order_id = o2.id
                            WHERE o2.tenant_id = @TenantId
                            AND o2.order_date < DATE_SUB(DATE_FORMAT(@StartDate, '%Y-%m-01'), INTERVAL 1 QUARTER)
                            AND o2.order_type IN (1, 2)
                            AND gd2.employee_id = gd.employee_id
                        ), 0) + COALESCE((
                            SELECT COUNT(DISTINCT o2.member_id)
                            FROM orders o2
                            INNER JOIN gym_daily gd2 ON gd2.order_id = o2.id
                            WHERE o2.tenant_id = @TenantId
                            AND o2.order_date BETWEEN @StartDate AND @EndDate
                            AND o2.order_type IN (1, 2)
                            AND gd2.employee_id = gd.employee_id
                            AND o2.member_id NOT IN (
                                SELECT DISTINCT o3.member_id
                                FROM orders o3
                                INNER JOIN gym_daily gd3 ON gd3.order_id = o3.id
                                WHERE o3.tenant_id = @TenantId
                                AND o3.order_date < DATE_SUB(DATE_FORMAT(@StartDate, '%Y-%m-01'), INTERVAL 1 QUARTER)
                                AND o3.order_type IN (1, 2)
                                AND gd3.employee_id = gd.employee_id
                            )
                        ), 0)) = 0 THEN '0%'
                        ELSE CONCAT(
                            ROUND(
                                COALESCE((
                                    SELECT COUNT(DISTINCT o2.member_id)
                                    FROM orders o2
                                    INNER JOIN gym_daily gd2 ON gd2.order_id = o2.id
                                    WHERE o2.tenant_id = @TenantId
                                    AND o2.order_date < DATE_SUB(DATE_FORMAT(@StartDate, '%Y-%m-01'), INTERVAL 1 QUARTER)
                                    AND o2.order_type IN (1, 2)
                                    AND gd2.employee_id = gd.employee_id
                                ), 0) / (
                                    COALESCE((
                                        SELECT COUNT(DISTINCT o2.member_id)
                                        FROM orders o2
                                        INNER JOIN gym_daily gd2 ON gd2.order_id = o2.id
                                        WHERE o2.tenant_id = @TenantId
                                        AND o2.order_date < DATE_SUB(DATE_FORMAT(@StartDate, '%Y-%m-01'), INTERVAL 1 QUARTER)
                                        AND o2.order_type IN (1, 2)
                                        AND gd2.employee_id = gd.employee_id
                                    ), 0) + COALESCE((
                                        SELECT COUNT(DISTINCT o2.member_id)
                                        FROM orders o2
                                        INNER JOIN gym_daily gd2 ON gd2.order_id = o2.id
                                        WHERE o2.tenant_id = @TenantId
                                        AND o2.order_date BETWEEN @StartDate AND @EndDate
                                        AND o2.order_type IN (1, 2)
                                        AND gd2.employee_id = gd.employee_id
                                        AND o2.member_id NOT IN (
                                            SELECT DISTINCT o3.member_id
                                            FROM orders o3
                                            INNER JOIN gym_daily gd3 ON gd3.order_id = o3.id
                                            WHERE o3.tenant_id = @TenantId
                                            AND o3.order_date < DATE_SUB(DATE_FORMAT(@StartDate, '%Y-%m-01'), INTERVAL 1 QUARTER)
                                            AND o3.order_type IN (1, 2)
                                            AND gd3.employee_id = gd.employee_id
                                        )
                                    ), 0)
                                ) * 100, 2
                            ), '%'
                        )
                    END
                ), '0%') AS proportion_continue_study
            FROM orders o
            INNER JOIN gym_daily gd ON gd.order_id = o.id
            INNER JOIN employees emp ON emp.id = gd.employee_id
            WHERE o.tenant_id = @TenantId
            AND o.order_date BETWEEN @StartDate AND @EndDate
            AND o.order_type = 1
            {employeeFilter}
            GROUP BY QUARTER(o.order_date), gd.employee_id, CONCAT(emp.first_name, ' ', emp.last_name)
            ORDER BY QUARTER(o.order_date), gd.employee_id
            LIMIT @PageLimit OFFSET @Offset;

            SELECT COUNT(DISTINCT CONCAT(QUARTER(o.order_date), gd.employee_id)) as total
            FROM orders o
            INNER JOIN gym_daily gd ON gd.order_id = o.id
            WHERE o.tenant_id = @TenantId
            AND o.order_date BETWEEN @StartDate AND @EndDate
            AND o.order_type = 1
            {employeeFilter};
        ";
            }

            /* Execute query */
            using var multi = await _dbConnection.QueryMultipleAsync(query, parameters);
            var dataList = (await multi.ReadAsync<ReportEfficiencyLessonEachHlvDtos>()).AsList();
            var totalRecords = await multi.ReadSingleAsync<int>();

            /* Calculate total pages */
            var totalPages = (int)Math.Ceiling((double)totalRecords / page_limit);

            return new MethodCommon.ResponseData<List<ReportEfficiencyLessonEachHlvDtos>>
            {
                meta = new MethodCommon.Meta
                {
                    status_code = 200,
                    message = "Success",
                    pagination = new MethodCommon.PaginatedData(
                        total: totalRecords,
                        count: dataList.Count,
                        per_page: page_limit,
                        current_page: page,
                        total_pages: totalPages
                    )
                },
                data = dataList,
                recordsFiltered = totalRecords,
                recordsTotal = totalRecords
            };
        }


        public async Task<CustomReturnDataExcel<List<ReportEfficiencyLessonEachHlvDtos>>> ReportEfficiencyLessonEachHlvExportExcel(
        string topic,
        int year,
        int by_month_or_precious,
        List<int>? employeee_ids,
        CancellationToken cancellationToken
        )
        {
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

            /* Use DynamicParameters instead of anonymous object */
            var parameters = new DynamicParameters();
            parameters.Add("TenantId", tenantId);
            parameters.Add("StartDate", startDate);
            parameters.Add("EndDate", endDate);

            /* Build WHERE condition for employee filter */
            string employeeFilter = "";
            if (employeee_ids != null && employeee_ids.Any())
            {
                employeeFilter = "AND gd.employee_id IN @EmployeeIds";
                parameters.Add("EmployeeIds", employeee_ids);
            }

            /* Build query */
            string query;
            if (by_month_or_precious == 1)
            {
                query = $@"
            SELECT 
                DATE_FORMAT(o.order_date, '%Y-%m') AS month_year,
                gd.employee_id AS id_HLV,
                CONCAT(emp.first_name, ' ', emp.last_name) AS name_HLV,
                COALESCE((
                    SELECT COUNT(gd2.order_id)
                    FROM orders o2
                    INNER JOIN gym_daily gd2 ON gd2.order_id = o2.id
                    WHERE o2.tenant_id = @TenantId
                    AND o2.order_date BETWEEN @StartDate AND @EndDate
                    AND o2.order_type = 0
                    AND gd2.employee_id = gd.employee_id
                ), 0) AS number_teach_member,
                COALESCE((
                    SELECT COUNT(gd2.order_id)
                    FROM orders o2
                    INNER JOIN gym_daily gd2 ON gd2.order_id = o2.id
                    WHERE o2.tenant_id = @TenantId
                    AND o2.order_date BETWEEN @StartDate AND @EndDate
                    AND o2.order_type = 2
                    AND gd2.employee_id = gd.employee_id
                ), 0) AS number_teach_class,
                COALESCE((
                    SELECT COUNT(gd2.order_id)
                    FROM orders o2
                    INNER JOIN gym_daily gd2 ON gd2.order_id = o2.id
                    WHERE o2.tenant_id = @TenantId
                    AND o2.order_date BETWEEN @StartDate AND @EndDate
                    AND o2.order_type IN (0, 2)
                    AND gd2.employee_id = gd.employee_id
                ), 0) AS total_number_teach,
                COALESCE((
                    SELECT COUNT(DISTINCT o2.member_id)
                    FROM orders o2
                    INNER JOIN gym_daily gd2 ON gd2.order_id = o2.id
                    WHERE o2.tenant_id = @TenantId
                    AND o2.order_date < DATE_FORMAT(o.order_date, '%Y-%m-01')
                    AND o2.order_type IN (1, 2)
                    AND gd2.employee_id = gd.employee_id
                ), 0) AS number_member_old,
                COALESCE((
                    SELECT COUNT(DISTINCT o2.member_id)
                    FROM orders o2
                    INNER JOIN gym_daily gd2 ON gd2.order_id = o2.id
                    WHERE o2.tenant_id = @TenantId
                    AND o2.order_date BETWEEN DATE_FORMAT(o.order_date, '%Y-%m-01') AND LAST_DAY(o.order_date)
                    AND o2.order_type IN (1, 2)
                    AND gd2.employee_id = gd.employee_id
                    AND o2.member_id NOT IN (
                        SELECT DISTINCT o3.member_id
                        FROM orders o3
                        INNER JOIN gym_daily gd3 ON gd3.order_id = o3.id
                        WHERE o3.tenant_id = @TenantId
                        AND o3.order_date < DATE_FORMAT(o.order_date, '%Y-%m-01')
                        AND o3.order_type IN (1, 2)
                        AND gd3.employee_id = gd.employee_id
                    )
                ), 0) AS number_member_new,
                COALESCE((
                    CASE 
                        WHEN (COALESCE((
                            SELECT COUNT(DISTINCT o2.member_id)
                            FROM orders o2
                            INNER JOIN gym_daily gd2 ON gd2.order_id = o2.id
                            WHERE o2.tenant_id = @TenantId
                            AND o2.order_date < DATE_FORMAT(o.order_date, '%Y-%m-01')
                            AND o2.order_type IN (1, 2)
                            AND gd2.employee_id = gd.employee_id
                        ), 0) + COALESCE((
                            SELECT COUNT(DISTINCT o2.member_id)
                            FROM orders o2
                            INNER JOIN gym_daily gd2 ON gd2.order_id = o2.id
                            WHERE o2.tenant_id = @TenantId
                            AND o2.order_date BETWEEN DATE_FORMAT(o.order_date, '%Y-%m-01') AND LAST_DAY(o.order_date)
                            AND o2.order_type IN (1, 2)
                            AND gd2.employee_id = gd.employee_id
                            AND o2.member_id NOT IN (
                                SELECT DISTINCT o3.member_id
                                FROM orders o3
                                INNER JOIN gym_daily gd3 ON gd3.order_id = o3.id
                                WHERE o3.tenant_id = @TenantId
                                AND o3.order_date < DATE_FORMAT(o.order_date, '%Y-%m-01')
                                AND o3.order_type IN (1, 2)
                                AND gd3.employee_id = gd.employee_id
                            )
                        ), 0)) = 0 THEN '0%'
                        ELSE CONCAT(
                            ROUND(
                                COALESCE((
                                    SELECT COUNT(DISTINCT o2.member_id)
                                    FROM orders o2
                                    INNER JOIN gym_daily gd2 ON gd2.order_id = o2.id
                                    WHERE o2.tenant_id = @TenantId
                                    AND o2.order_date < DATE_FORMAT(o.order_date, '%Y-%m-01')
                                    AND o2.order_type IN (1, 2)
                                    AND gd2.employee_id = gd.employee_id
                                ), 0) / (
                                    COALESCE((
                                        SELECT COUNT(DISTINCT o2.member_id)
                                        FROM orders o2
                                        INNER JOIN gym_daily gd2 ON gd2.order_id = o2.id
                                        WHERE o2.tenant_id = @TenantId
                                        AND o2.order_date < DATE_FORMAT(o.order_date, '%Y-%m-01')
                                        AND o2.order_type IN (1, 2)
                                        AND gd2.employee_id = gd.employee_id
                                    ), 0) + COALESCE((
                                        SELECT COUNT(DISTINCT o2.member_id)
                                        FROM orders o2
                                        INNER JOIN gym_daily gd2 ON gd2.order_id = o2.id
                                        WHERE o2.tenant_id = @TenantId
                                        AND o2.order_date BETWEEN DATE_FORMAT(o.order_date, '%Y-%m-01') AND LAST_DAY(o.order_date)
                                        AND o2.order_type IN (1, 2)
                                        AND gd2.employee_id = gd.employee_id
                                        AND o2.member_id NOT IN (
                                            SELECT DISTINCT o3.member_id
                                            FROM orders o3
                                            INNER JOIN gym_daily gd3 ON gd3.order_id = o3.id
                                            WHERE o3.tenant_id = @TenantId
                                            AND o3.order_date < DATE_FORMAT(o.order_date, '%Y-%m-01')
                                            AND o3.order_type IN (1, 2)
                                            AND gd3.employee_id = gd.employee_id
                                        )
                                    ), 0)
                                ) * 100, 2
                            ), '%'
                        )
                    END
                ), '0%') AS proportion_continue_study
            FROM orders o
            INNER JOIN gym_daily gd ON gd.order_id = o.id
            INNER JOIN employees emp ON emp.id = gd.employee_id
            WHERE o.tenant_id = @TenantId
            AND o.order_date BETWEEN @StartDate AND @EndDate
            AND o.order_type = 1
            {employeeFilter}
            GROUP BY DATE_FORMAT(o.order_date, '%Y-%m'), gd.employee_id, CONCAT(emp.first_name, ' ', emp.last_name)
            ORDER BY DATE_FORMAT(o.order_date, '%Y-%m'), gd.employee_id;

            SELECT COUNT(DISTINCT CONCAT(DATE_FORMAT(o.order_date, '%Y-%m'), gd.employee_id)) as total
            FROM orders o
            INNER JOIN gym_daily gd ON gd.order_id = o.id
            WHERE o.tenant_id = @TenantId
            AND o.order_date BETWEEN @StartDate AND @EndDate
            AND o.order_type = 1
            {employeeFilter};
        ";
            }
            else
            {
                query = $@"
            SELECT 
                CONCAT(YEAR(o.order_date), '-Q', QUARTER(o.order_date)) AS month_year,
                gd.employee_id AS id_HLV,
                CONCAT(emp.first_name, ' ', emp.last_name) AS name_HLV,
                COALESCE((
                    SELECT COUNT(gd2.order_id)
                    FROM orders o2
                    INNER JOIN gym_daily gd2 ON gd2.order_id = o2.id
                    WHERE o2.tenant_id = @TenantId
                    AND o2.order_date BETWEEN @StartDate AND @EndDate
                    AND o2.order_type = 0
                    AND gd2.employee_id = gd.employee_id
                ), 0) AS number_teach_member,
                COALESCE((
                    SELECT COUNT(gd2.order_id)
                    FROM orders o2
                    INNER JOIN gym_daily gd2 ON gd2.order_id = o2.id
                    WHERE o2.tenant_id = @TenantId
                    AND o2.order_date BETWEEN @StartDate AND @EndDate
                    AND o2.order_type = 2
                    AND gd2.employee_id = gd.employee_id
                ), 0) AS number_teach_class,
                COALESCE((
                    SELECT COUNT(gd2.order_id)
                    FROM orders o2
                    INNER JOIN gym_daily gd2 ON gd2.order_id = o2.id
                    WHERE o2.tenant_id = @TenantId
                    AND o2.order_date BETWEEN @StartDate AND @EndDate
                    AND o2.order_type IN (0, 2)
                    AND gd2.employee_id = gd.employee_id
                ), 0) AS total_number_teach,
                COALESCE((
                    SELECT COUNT(DISTINCT o2.member_id)
                    FROM orders o2
                    INNER JOIN gym_daily gd2 ON gd2.order_id = o2.id
                    WHERE o2.tenant_id = @TenantId
                    AND o2.order_date < DATE_SUB(DATE_FORMAT(@StartDate, '%Y-%m-01'), INTERVAL 1 QUARTER)
                    AND o2.order_type IN (1, 2)
                    AND gd2.employee_id = gd.employee_id
                ), 0) AS number_member_old,
                COALESCE((
                    SELECT COUNT(DISTINCT o2.member_id)
                    FROM orders o2
                    INNER JOIN gym_daily gd2 ON gd2.order_id = o2.id
                    WHERE o2.tenant_id = @TenantId
                    AND o2.order_date BETWEEN @StartDate AND @EndDate
                    AND o2.order_type IN (1, 2)
                    AND gd2.employee_id = gd.employee_id
                    AND o2.member_id NOT IN (
                        SELECT DISTINCT o3.member_id
                        FROM orders o3
                        INNER JOIN gym_daily gd3 ON gd3.order_id = o3.id
                        WHERE o3.tenant_id = @TenantId
                        AND o3.order_date < DATE_SUB(DATE_FORMAT(@StartDate, '%Y-%m-01'), INTERVAL 1 QUARTER)
                        AND o3.order_type IN (1, 2)
                        AND gd3.employee_id = gd.employee_id
                    )
                ), 0) AS number_member_new,
                COALESCE((
                    CASE 
                        WHEN (COALESCE((
                            SELECT COUNT(DISTINCT o2.member_id)
                            FROM orders o2
                            INNER JOIN gym_daily gd2 ON gd2.order_id = o2.id
                            WHERE o2.tenant_id = @TenantId
                            AND o2.order_date < DATE_SUB(DATE_FORMAT(@StartDate, '%Y-%m-01'), INTERVAL 1 QUARTER)
                            AND o2.order_type IN (1, 2)
                            AND gd2.employee_id = gd.employee_id
                        ), 0) + COALESCE((
                            SELECT COUNT(DISTINCT o2.member_id)
                            FROM orders o2
                            INNER JOIN gym_daily gd2 ON gd2.order_id = o2.id
                            WHERE o2.tenant_id = @TenantId
                            AND o2.order_date BETWEEN @StartDate AND @EndDate
                            AND o2.order_type IN (1, 2)
                            AND gd2.employee_id = gd.employee_id
                            AND o2.member_id NOT IN (
                                SELECT DISTINCT o3.member_id
                                FROM orders o3
                                INNER JOIN gym_daily gd3 ON gd3.order_id = o3.id
                                WHERE o3.tenant_id = @TenantId
                                AND o3.order_date < DATE_SUB(DATE_FORMAT(@StartDate, '%Y-%m-01'), INTERVAL 1 QUARTER)
                                AND o3.order_type IN (1, 2)
                                AND gd3.employee_id = gd.employee_id
                            )
                        ), 0)) = 0 THEN '0%'
                        ELSE CONCAT(
                            ROUND(
                                COALESCE((
                                    SELECT COUNT(DISTINCT o2.member_id)
                                    FROM orders o2
                                    INNER JOIN gym_daily gd2 ON gd2.order_id = o2.id
                                    WHERE o2.tenant_id = @TenantId
                                    AND o2.order_date < DATE_SUB(DATE_FORMAT(@StartDate, '%Y-%m-01'), INTERVAL 1 QUARTER)
                                    AND o2.order_type IN (1, 2)
                                    AND gd2.employee_id = gd.employee_id
                                ), 0) / (
                                    COALESCE((
                                        SELECT COUNT(DISTINCT o2.member_id)
                                        FROM orders o2
                                        INNER JOIN gym_daily gd2 ON gd2.order_id = o2.id
                                        WHERE o2.tenant_id = @TenantId
                                        AND o2.order_date < DATE_SUB(DATE_FORMAT(@StartDate, '%Y-%m-01'), INTERVAL 1 QUARTER)
                                        AND o2.order_type IN (1, 2)
                                        AND gd2.employee_id = gd.employee_id
                                    ), 0) + COALESCE((
                                        SELECT COUNT(DISTINCT o2.member_id)
                                        FROM orders o2
                                        INNER JOIN gym_daily gd2 ON gd2.order_id = o2.id
                                        WHERE o2.tenant_id = @TenantId
                                        AND o2.order_date BETWEEN @StartDate AND @EndDate
                                        AND o2.order_type IN (1, 2)
                                        AND gd2.employee_id = gd.employee_id
                                        AND o2.member_id NOT IN (
                                            SELECT DISTINCT o3.member_id
                                            FROM orders o3
                                            INNER JOIN gym_daily gd3 ON gd3.order_id = o3.id
                                            WHERE o3.tenant_id = @TenantId
                                            AND o3.order_date < DATE_SUB(DATE_FORMAT(@StartDate, '%Y-%m-01'), INTERVAL 1 QUARTER)
                                            AND o3.order_type IN (1, 2)
                                            AND gd3.employee_id = gd.employee_id
                                        )
                                    ), 0)
                                ) * 100, 2
                            ), '%'
                        )
                    END
                ), '0%') AS proportion_continue_study
            FROM orders o
            INNER JOIN gym_daily gd ON gd.order_id = o.id
            INNER JOIN employees emp ON emp.id = gd.employee_id
            WHERE o.tenant_id = @TenantId
            AND o.order_date BETWEEN @StartDate AND @EndDate
            AND o.order_type = 1
            {employeeFilter}
            GROUP BY QUARTER(o.order_date), gd.employee_id, CONCAT(emp.first_name, ' ', emp.last_name)
            ORDER BY QUARTER(o.order_date), gd.employee_id;

            SELECT COUNT(DISTINCT CONCAT(QUARTER(o.order_date), gd.employee_id)) as total
            FROM orders o
            INNER JOIN gym_daily gd ON gd.order_id = o.id
            WHERE o.tenant_id = @TenantId
            AND o.order_date BETWEEN @StartDate AND @EndDate
            AND o.order_type = 1
            {employeeFilter};
        ";
            }

            /* Execute query */
            using var multi = await _dbConnection.QueryMultipleAsync(query, parameters);
            var dataList = (await multi.ReadAsync<ReportEfficiencyLessonEachHlvDtos>()).AsList();


            var fileName = $"Report_revenue_service{DateTime.UtcNow.Ticks}.xlsx";
            var filePath = $"{tenant_code}/excel/exports/{fileName}";
            return new CustomReturnDataExcel<List<ReportEfficiencyLessonEachHlvDtos>>
            {
                config = new Configs
                {
                    template_file = "BRD_BA_bao_cao_hieu_suat_lesson_hlv.xlsx",
                    file_name = fileName,
                    topic = topic,
                    tenant_code = tenant_code,
                    template_level = 1.0,
                    file_path = filePath,
                    dir_template = "\\/var\\/www\\/nextcrm-worker\\/storage\\/app\\/public\\/excel_templates",
                    dir_tmp = "\\/var\\/www\\/nextcrm-worker\\/storage\\/app\\/public\\/excel_tmp"
                },
                global_marker = new GlobalMarkerSample
                {
                    report_name = "BÁO CÁO HIỆU XUẤT LESSON TỪNG HLV",
                    start_date = startDate.ToString("yyyy-MM-dd"),
                    end_date = endDate.ToString("yyyy-MM-dd")
                },
                data = dataList.ToList(),
            };
        }
    }
}
