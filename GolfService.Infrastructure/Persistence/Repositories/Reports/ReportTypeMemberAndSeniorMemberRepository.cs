using System.Data;
using GolfService.Application.Common.Dtos.Reports.ReportTypeMemberAndSeniorMember;
using GolfService.Application.Common.Interfaces.Reports;
using GolfService.Application.Helper.Common;
using GolfService.Share.Handler;
using Dapper;
using GolfService.Application.Common.Dtos.Reports.ReportRevenueService;
using GolfService.Application.Common.Dtos.Reports.ReportEfficiencyLessonEachHlv;
using MassTransit.Testing.Implementations;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace GolfService.Infrastructure.Persistence.Repositories.Reports;
public class ReportTypeMemberAndSeniorMemberRepository : IReportTypeMemberAndSeniorMemberRepositories
{
    private readonly IDbConnection _dbConnection;
    private readonly TenantProvider _tenantProvider;

    public ReportTypeMemberAndSeniorMemberRepository(IDbConnection dbConnection, TenantProvider tenantProvider)
    {
        _dbConnection = dbConnection;
        _tenantProvider = tenantProvider;
    }

    public async Task<MethodCommon.ResponseData<List<ReportTypeMemberAndSeniorMemberDtos>>> GetReportTypeMemberAndSeniorMemberAsync(
        int year,
        int by_month_or_precious,
        decimal? from_type_member,
        decimal? to_type_member,
        decimal? from_number_year_continue_is_member,
        decimal? to_number_year_continue_is_member,
        int page,
        int page_limit,
        CancellationToken cancellationToken
    )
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

        /* Base query parameters */
        var parameters = new
        {
            TenantId = tenantId,
            StartDate = startDate,
            EndDate = endDate,
            Offset = (page - 1) * page_limit,
            PageLimit = page_limit,
            FromTypeMember = from_type_member,
            ToTypeMember = to_type_member,
            FromNumberYearContinueIsMember = from_number_year_continue_is_member,
            ToNumberYearContinueIsMember = to_number_year_continue_is_member
        };

        /* Build query */
        string query;
        string countQuery;
        if (by_month_or_precious == 1)
        {
            query = @"
                WITH RankedOrders AS (
                    SELECT 
                        DATE_FORMAT(o.order_date, '%Y-%m') AS month_year,
                        m.id AS id_customer,
                        COALESCE(m.full_name, '') AS name_customer,
                        CASE 
                            WHEN o.is_active = 0 
                            THEN ((o.number_month + o.promotion_number_month) * 30 + (o.number_day + o.promotion_number_day)) / 365.0
                            ELSE (DATEDIFF(o.expire_date, o.begin_date) - 
                                  COALESCE((
                                      SELECT SUM(fz.number_day_freeze)
                                      FROM order_freeze fz 
                                      WHERE fz.order_id = o.id AND fz.is_active = 1 
                                      GROUP BY fz.order_id
                                  ), 0) + 1) / 365.0 
                        END AS number_year,
                        CASE 
                            WHEN o.order_status = 1 THEN 'new'
                            WHEN o.order_status = 2 THEN 're_new'
                        END AS type_package,
                        ROW_NUMBER() OVER (PARTITION BY m.id ORDER BY 
                            CASE 
                                WHEN o.is_active = 0 
                                THEN ((o.number_month + o.promotion_number_month) * 30 + (o.number_day + o.promotion_number_day)) / 365.0
                                ELSE (DATEDIFF(o.expire_date, o.begin_date) - 
                                      COALESCE((
                                          SELECT SUM(fz.number_day_freeze)
                                          FROM order_freeze fz 
                                          WHERE fz.order_id = o.id AND fz.is_active = 1 
                                          GROUP BY fz.order_id
                                      ), 0) + 1) / 365.0 
                            END DESC
                        ) AS rn,
                        DATEDIFF(
                            (SELECT MAX(o2.order_date) 
                             FROM orders o2 
                             WHERE o2.member_id = m.id 
                             AND o2.tenant_id = @TenantId 
                             AND o2.order_date BETWEEN @StartDate AND @EndDate
                             AND o2.order_status IN (1, 2)
                             AND o2.order_type = 0),
                            (SELECT MIN(o2.order_date) 
                             FROM orders o2 
                             WHERE o2.member_id = m.id
                             AND o2.tenant_id = @TenantId 
                             AND o2.order_date BETWEEN @StartDate AND @EndDate
                             AND o2.order_status IN (1, 2)
                             AND o2.order_type = 0)
                        ) / 365.0 AS number_year_continue_is_member
                    FROM orders o
                    INNER JOIN gym_daily gd ON gd.order_id = o.id
                    LEFT JOIN members m ON m.id = o.member_id
                    WHERE o.tenant_id = @TenantId
                    AND o.order_date BETWEEN @StartDate AND @EndDate
                    AND o.order_status IN (1, 2)
                    AND o.order_type = 0
                )
                SELECT 
                    month_year,
                    id_customer,
                    name_customer,
                    number_year,
                    type_package,
                    number_year_continue_is_member
                FROM RankedOrders
                WHERE rn = 1
                AND (@FromTypeMember IS NULL OR number_year >= @FromTypeMember)
                AND (@ToTypeMember IS NULL OR number_year <= @ToTypeMember)
                AND (@FromNumberYearContinueIsMember IS NULL OR number_year_continue_is_member >= @FromNumberYearContinueIsMember)
                AND (@ToNumberYearContinueIsMember IS NULL OR number_year_continue_is_member <= @ToNumberYearContinueIsMember)
                GROUP BY 
                    month_year,
                    id_customer,
                    name_customer,
                    number_year,
                    type_package,
                    number_year_continue_is_member
                ORDER BY month_year
                LIMIT @PageLimit OFFSET @Offset";

            countQuery = @"
                WITH RankedOrders AS (
                    SELECT 
                        m.id AS id_customer,
                        ROW_NUMBER() OVER (PARTITION BY m.id ORDER BY 
                            CASE 
                                WHEN o.is_active = 0 
                                THEN ((o.number_month + o.promotion_number_month) * 30 + (o.number_day + o.promotion_number_day)) / 365.0
                                ELSE (DATEDIFF(o.expire_date, o.begin_date) - 
                                      COALESCE((
                                          SELECT SUM(fz.number_day_freeze)
                                          FROM order_freeze fz 
                                          WHERE fz.order_id = o.id AND fz.is_active = 1 
                                          GROUP BY fz.order_id
                                      ), 0) + 1) / 365.0 
                            END DESC
                        ) AS rn,
                        DATEDIFF(
                            (SELECT MAX(o2.order_date) 
                             FROM orders o2 
                             WHERE o2.member_id = m.id 
                             AND o2.tenant_id = @TenantId 
                             AND o2.order_date BETWEEN @StartDate AND @EndDate
                             AND o2.order_status IN (1, 2)
                             AND o2.order_type = 0),
                            (SELECT MIN(o2.order_date) 
                             FROM orders o2 
                             WHERE o2.member_id = m.id
                             AND o2.tenant_id = @TenantId 
                             AND o2.order_date BETWEEN @StartDate AND @EndDate
                             AND o2.order_status IN (1, 2)
                             AND o2.order_type = 0)
                        ) / 365.0 AS number_year_continue_is_member,
                        CASE 
                            WHEN o.is_active = 0 
                            THEN ((o.number_month + o.promotion_number_month) * 30 + (o.number_day + o.promotion_number_day)) / 365.0
                            ELSE (DATEDIFF(o.expire_date, o.begin_date) - 
                                  COALESCE((
                                      SELECT SUM(fz.number_day_freeze)
                                      FROM order_freeze fz 
                                      WHERE fz.order_id = o.id AND fz.is_active = 1 
                                      GROUP BY fz.order_id
                                  ), 0) + 1) / 365.0 
                        END AS number_year
                    FROM orders o
                    INNER JOIN gym_daily gd ON gd.order_id = o.id
                    LEFT JOIN members m ON m.id = o.member_id
                    WHERE o.tenant_id = @TenantId
                    AND o.order_date BETWEEN @StartDate AND @EndDate
                    AND o.order_status IN (1, 2)
                    AND o.order_type = 0
                )
                SELECT COUNT(DISTINCT id_customer)
                FROM RankedOrders
                WHERE rn = 1
                AND (@FromTypeMember IS NULL OR number_year >= @FromTypeMember)
                AND (@ToTypeMember IS NULL OR number_year <= @ToTypeMember)
                AND (@FromNumberYearContinueIsMember IS NULL OR number_year_continue_is_member >= @FromNumberYearContinueIsMember)
                AND (@ToNumberYearContinueIsMember IS NULL OR number_year_continue_is_member <= @ToNumberYearContinueIsMember)";
        }
        else
        {
            query = @"
                WITH RankedOrders AS (
                    SELECT 
                        CONCAT(YEAR(o.order_date), '-Q', QUARTER(o.order_date)) AS month_year,
                        m.id AS id_customer,
                        COALESCE(m.full_name, '') AS name_customer,
                        CASE 
                            WHEN o.is_active = 0 
                            THEN ((o.number_month + o.promotion_number_month) * 30 + (o.number_day + o.promotion_number_day)) / 365.0
                            ELSE (DATEDIFF(o.expire_date, o.begin_date) - 
                                  COALESCE((
                                      SELECT SUM(fz.number_day_freeze)
                                      FROM order_freeze fz 
                                      WHERE fz.order_id = o.id AND fz.is_active = 1 
                                      GROUP BY fz.order_id
                                  ), 0) + 1) / 365.0 
                        END AS number_year,
                        CASE 
                            WHEN o.order_status = 1 THEN 'new'
                            WHEN o.order_status = 2 THEN 're_new'
                        END AS type_package,
                        ROW_NUMBER() OVER (PARTITION BY m.id ORDER BY 
                            CASE 
                                WHEN o.is_active = 0 
                                THEN ((o.number_month + o.promotion_number_month) * 30 + (o.number_day + o.promotion_number_day)) / 365.0
                                ELSE (DATEDIFF(o.expire_date, o.begin_date) - 
                                      COALESCE((
                                          SELECT SUM(fz.number_day_freeze)
                                          FROM order_freeze fz 
                                          WHERE fz.order_id = o.id AND fz.is_active = 1 
                                          GROUP BY fz.order_id
                                      ), 0) + 1) / 365.0 
                            END DESC
                        ) AS rn,
                        DATEDIFF(
                            (SELECT MAX(o2.order_date) 
                             FROM orders o2 
                             WHERE o2.member_id = m.id 
                             AND o2.tenant_id = @TenantId 
                             AND o2.order_date BETWEEN @StartDate AND @EndDate
                             AND o2.order_status IN (1, 2)
                             AND o2.order_type = 0),
                            (SELECT MIN(o2.order_date) 
                             FROM orders o2 
                             WHERE o2.member_id = m.id
                             AND o2.tenant_id = @TenantId 
                             AND o2.order_date BETWEEN @StartDate AND @EndDate
                             AND o2.order_status IN (1, 2)
                             AND o2.order_type = 0)
                        ) / 365.0 AS number_year_continue_is_member
                    FROM orders o
                    INNER JOIN gym_daily gd ON gd.order_id = o.id
                    LEFT JOIN members m ON m.id = o.member_id
                    WHERE o.tenant_id = @TenantId
                    AND o.order_date BETWEEN @StartDate AND @EndDate
                    AND o.order_status IN (1, 2)
                    AND o.order_type = 0
                )
                SELECT 
                    month_year,
                    id_customer,
                    name_customer,
                    number_year,
                    type_package,
                    number_year_continue_is_member
                FROM RankedOrders
                WHERE rn = 1
                AND (@FromTypeMember IS NULL OR number_year >= @FromTypeMember)
                AND (@ToTypeMember IS NULL OR number_year <= @ToTypeMember)
                AND (@FromNumberYearContinueIsMember IS NULL OR number_year_continue_is_member >= @FromNumberYearContinueIsMember)
                AND (@ToNumberYearContinueIsMember IS NULL OR number_year_continue_is_member <= @ToNumberYearContinueIsMember)
                GROUP BY 
                    month_year,
                    id_customer,
                    name_customer,
                    number_year,
                    type_package,
                    number_year_continue_is_member
                ORDER BY month_year
                LIMIT @PageLimit OFFSET @Offset";

            countQuery = @"
                WITH RankedOrders AS (
                    SELECT 
                        m.id AS id_customer,
                        ROW_NUMBER() OVER (PARTITION BY m.id ORDER BY 
                            CASE 
                                WHEN o.is_active = 0 
                                THEN ((o.number_month + o.promotion_number_month) * 30 + (o.number_day + o.promotion_number_day)) / 365.0
                                ELSE (DATEDIFF(o.expire_date, o.begin_date) - 
                                      COALESCE((
                                          SELECT SUM(fz.number_day_freeze)
                                          FROM order_freeze fz 
                                          WHERE fz.order_id = o.id AND fz.is_active = 1 
                                          GROUP BY fz.order_id
                                      ), 0) + 1) / 365.0 
                            END DESC
                        ) AS rn,
                        DATEDIFF(
                            (SELECT MAX(o2.order_date) 
                             FROM orders o2 
                             WHERE o2.member_id = m.id 
                             AND o2.tenant_id = @TenantId 
                             AND o2.order_date BETWEEN @StartDate AND @EndDate
                             AND o2.order_status IN (1, 2)
                             AND o2.order_type = 0),
                            (SELECT MIN(o2.order_date) 
                             FROM orders o2 
                             WHERE o2.member_id = m.id
                             AND o2.tenant_id = @TenantId 
                             AND o2.order_date BETWEEN @StartDate AND @EndDate
                             AND o2.order_status IN (1, 2)
                             AND o2.order_type = 0)
                        ) / 365.0 AS number_year_continue_is_member,
                        CASE 
                            WHEN o.is_active = 0 
                            THEN ((o.number_month + o.promotion_number_month) * 30 + (o.number_day + o.promotion_number_day)) / 365.0
                            ELSE (DATEDIFF(o.expire_date, o.begin_date) - 
                                  COALESCE((
                                      SELECT SUM(fz.number_day_freeze)
                                      FROM order_freeze fz 
                                      WHERE fz.order_id = o.id AND fz.is_active = 1 
                                      GROUP BY fz.order_id
                                  ), 0) + 1) / 365.0 
                        END AS number_year
                    FROM orders o
                    INNER JOIN gym_daily gd ON gd.order_id = o.id
                    LEFT JOIN members m ON m.id = o.member_id
                    WHERE o.tenant_id = @TenantId
                    AND o.order_date BETWEEN @StartDate AND @EndDate
                    AND o.order_status IN (1, 2)
                    AND o.order_type = 0
                )
                SELECT COUNT(DISTINCT id_customer)
                FROM RankedOrders
                WHERE rn = 1
                AND (@FromTypeMember IS NULL OR number_year >= @FromTypeMember)
                AND (@ToTypeMember IS NULL OR number_year <= @ToTypeMember)
                AND (@FromNumberYearContinueIsMember IS NULL OR number_year_continue_is_member >= @FromNumberYearContinueIsMember)
                AND (@ToNumberYearContinueIsMember IS NULL OR number_year_continue_is_member <= @ToNumberYearContinueIsMember)";
        }

        /* Execute queries */
        var dataList = await _dbConnection.QueryAsync<ReportTypeMemberAndSeniorMemberDtos>(query, parameters);
        var totalRecords = await _dbConnection.ExecuteScalarAsync<int>(countQuery, parameters);
        var totalPages = (int)Math.Ceiling((double)totalRecords / page_limit);

        return new MethodCommon.ResponseData<List<ReportTypeMemberAndSeniorMemberDtos>>
        {
            meta = new MethodCommon.Meta
            {
                status_code = 200,
                message = "Success",
                pagination = new MethodCommon.PaginatedData(
                    total: totalRecords,
                    count: dataList.AsList().Count,
                    per_page: page_limit,
                    current_page: page,
                    total_pages: totalPages
                )
            },
            data = dataList.AsList(),
            recordsFiltered = totalRecords,
            recordsTotal = totalRecords
        };
    }

    public async Task<CustomReturnDataExcel<List<ReportTypeMemberAndSeniorMemberDtos>>> GetReportTypeMemberAndSeniorMemberExportExcelAsync(
        string topic,
        int year,
        int by_month_or_precious,
        decimal? from_type_member,
        decimal? to_type_member,
        decimal? from_number_year_continue_is_member,
        decimal? to_number_year_continue_is_member,
        CancellationToken cancellationToken
    )
    {
        var tenantId = await _tenantProvider.GetTenantIdAsync(cancellationToken);
        var tenant_code = await _tenantProvider.ExcuteGetTenantCode(tenantId, cancellationToken);

        var fileName = $"Report_revenue_service{DateTime.UtcNow.Ticks}.xlsx";
        var filePath = $"{tenant_code}/excel/exports/{fileName}";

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
            FromTypeMember = from_type_member,
            ToTypeMember = to_type_member,
            FromNumberYearContinueIsMember = from_number_year_continue_is_member,
            ToNumberYearContinueIsMember = to_number_year_continue_is_member
        };

        /* Build query */
        string query;
        string countQuery;
        if (by_month_or_precious == 1)
        {
            query = @"
                WITH RankedOrders AS (
                    SELECT 
                        DATE_FORMAT(o.order_date, '%Y-%m') AS month_year,
                        m.id AS id_customer,
                        COALESCE(m.full_name, '') AS name_customer,
                        CASE 
                            WHEN o.is_active = 0 
                            THEN ((o.number_month + o.promotion_number_month) * 30 + (o.number_day + o.promotion_number_day)) / 365.0
                            ELSE (DATEDIFF(o.expire_date, o.begin_date) - 
                                  COALESCE((
                                      SELECT SUM(fz.number_day_freeze)
                                      FROM order_freeze fz 
                                      WHERE fz.order_id = o.id AND fz.is_active = 1 
                                      GROUP BY fz.order_id
                                  ), 0) + 1) / 365.0 
                        END AS number_year,
                        CASE 
                            WHEN o.order_status = 1 THEN 'new'
                            WHEN o.order_status = 2 THEN 're_new'
                        END AS type_package,
                        ROW_NUMBER() OVER (PARTITION BY m.id ORDER BY 
                            CASE 
                                WHEN o.is_active = 0 
                                THEN ((o.number_month + o.promotion_number_month) * 30 + (o.number_day + o.promotion_number_day)) / 365.0
                                ELSE (DATEDIFF(o.expire_date, o.begin_date) - 
                                      COALESCE((
                                          SELECT SUM(fz.number_day_freeze)
                                          FROM order_freeze fz 
                                          WHERE fz.order_id = o.id AND fz.is_active = 1 
                                          GROUP BY fz.order_id
                                      ), 0) + 1) / 365.0 
                            END DESC
                        ) AS rn,
                        DATEDIFF(
                            (SELECT MAX(o2.order_date) 
                             FROM orders o2 
                             WHERE o2.member_id = m.id 
                             AND o2.tenant_id = @TenantId 
                             AND o2.order_date BETWEEN @StartDate AND @EndDate
                             AND o2.order_status IN (1, 2)
                             AND o2.order_type = 0),
                            (SELECT MIN(o2.order_date) 
                             FROM orders o2 
                             WHERE o2.member_id = m.id
                             AND o2.tenant_id = @TenantId 
                             AND o2.order_date BETWEEN @StartDate AND @EndDate
                             AND o2.order_status IN (1, 2)
                             AND o2.order_type = 0)
                        ) / 365.0 AS number_year_continue_is_member
                    FROM orders o
                    INNER JOIN gym_daily gd ON gd.order_id = o.id
                    LEFT JOIN members m ON m.id = o.member_id
                    WHERE o.tenant_id = @TenantId
                    AND o.order_date BETWEEN @StartDate AND @EndDate
                    AND o.order_status IN (1, 2)
                    AND o.order_type = 0
                )
                SELECT 
                    month_year,
                    id_customer,
                    name_customer,
                    number_year,
                    type_package,
                    number_year_continue_is_member
                FROM RankedOrders
                WHERE rn = 1
                AND (@FromTypeMember IS NULL OR number_year >= @FromTypeMember)
                AND (@ToTypeMember IS NULL OR number_year <= @ToTypeMember)
                AND (@FromNumberYearContinueIsMember IS NULL OR number_year_continue_is_member >= @FromNumberYearContinueIsMember)
                AND (@ToNumberYearContinueIsMember IS NULL OR number_year_continue_is_member <= @ToNumberYearContinueIsMember)
                GROUP BY 
                    month_year,
                    id_customer,
                    name_customer,
                    number_year,
                    type_package,
                    number_year_continue_is_member
                ORDER BY month_year";

            countQuery = @"
                WITH RankedOrders AS (
                    SELECT 
                        m.id AS id_customer,
                        ROW_NUMBER() OVER (PARTITION BY m.id ORDER BY 
                            CASE 
                                WHEN o.is_active = 0 
                                THEN ((o.number_month + o.promotion_number_month) * 30 + (o.number_day + o.promotion_number_day)) / 365.0
                                ELSE (DATEDIFF(o.expire_date, o.begin_date) - 
                                      COALESCE((
                                          SELECT SUM(fz.number_day_freeze)
                                          FROM order_freeze fz 
                                          WHERE fz.order_id = o.id AND fz.is_active = 1 
                                          GROUP BY fz.order_id
                                      ), 0) + 1) / 365.0 
                            END DESC
                        ) AS rn,
                        DATEDIFF(
                            (SELECT MAX(o2.order_date) 
                             FROM orders o2 
                             WHERE o2.member_id = m.id 
                             AND o2.tenant_id = @TenantId 
                             AND o2.order_date BETWEEN @StartDate AND @EndDate
                             AND o2.order_status IN (1, 2)
                             AND o2.order_type = 0),
                            (SELECT MIN(o2.order_date) 
                             FROM orders o2 
                             WHERE o2.member_id = m.id
                             AND o2.tenant_id = @TenantId 
                             AND o2.order_date BETWEEN @StartDate AND @EndDate
                             AND o2.order_status IN (1, 2)
                             AND o2.order_type = 0)
                        ) / 365.0 AS number_year_continue_is_member,
                        CASE 
                            WHEN o.is_active = 0 
                            THEN ((o.number_month + o.promotion_number_month) * 30 + (o.number_day + o.promotion_number_day)) / 365.0
                            ELSE (DATEDIFF(o.expire_date, o.begin_date) - 
                                  COALESCE((
                                      SELECT SUM(fz.number_day_freeze)
                                      FROM order_freeze fz 
                                      WHERE fz.order_id = o.id AND fz.is_active = 1 
                                      GROUP BY fz.order_id
                                  ), 0) + 1) / 365.0 
                        END AS number_year
                    FROM orders o
                    INNER JOIN gym_daily gd ON gd.order_id = o.id
                    LEFT JOIN members m ON m.id = o.member_id
                    WHERE o.tenant_id = @TenantId
                    AND o.order_date BETWEEN @StartDate AND @EndDate
                    AND o.order_status IN (1, 2)
                    AND o.order_type = 0
                )
                SELECT COUNT(DISTINCT id_customer)
                FROM RankedOrders
                WHERE rn = 1
                AND (@FromTypeMember IS NULL OR number_year >= @FromTypeMember)
                AND (@ToTypeMember IS NULL OR number_year <= @ToTypeMember)
                AND (@FromNumberYearContinueIsMember IS NULL OR number_year_continue_is_member >= @FromNumberYearContinueIsMember)
                AND (@ToNumberYearContinueIsMember IS NULL OR number_year_continue_is_member <= @ToNumberYearContinueIsMember)";
        }
        else
        {
            query = @"
                WITH RankedOrders AS (
                    SELECT 
                        CONCAT(YEAR(o.order_date), '-Q', QUARTER(o.order_date)) AS month_year,
                        m.id AS id_customer,
                        COALESCE(m.full_name, '') AS name_customer,
                        CASE 
                            WHEN o.is_active = 0 
                            THEN ((o.number_month + o.promotion_number_month) * 30 + (o.number_day + o.promotion_number_day)) / 365.0
                            ELSE (DATEDIFF(o.expire_date, o.begin_date) - 
                                  COALESCE((
                                      SELECT SUM(fz.number_day_freeze)
                                      FROM order_freeze fz 
                                      WHERE fz.order_id = o.id AND fz.is_active = 1 
                                      GROUP BY fz.order_id
                                  ), 0) + 1) / 365.0 
                        END AS number_year,
                        CASE 
                            WHEN o.order_status = 1 THEN 'new'
                            WHEN o.order_status = 2 THEN 're_new'
                        END AS type_package,
                        ROW_NUMBER() OVER (PARTITION BY m.id ORDER BY 
                            CASE 
                                WHEN o.is_active = 0 
                                THEN ((o.number_month + o.promotion_number_month) * 30 + (o.number_day + o.promotion_number_day)) / 365.0
                                ELSE (DATEDIFF(o.expire_date, o.begin_date) - 
                                      COALESCE((
                                          SELECT SUM(fz.number_day_freeze)
                                          FROM order_freeze fz 
                                          WHERE fz.order_id = o.id AND fz.is_active = 1 
                                          GROUP BY fz.order_id
                                      ), 0) + 1) / 365.0 
                            END DESC
                        ) AS rn,
                        DATEDIFF(
                            (SELECT MAX(o2.order_date) 
                             FROM orders o2 
                             WHERE o2.member_id = m.id 
                             AND o2.tenant_id = @TenantId 
                             AND o2.order_date BETWEEN @StartDate AND @EndDate
                             AND o2.order_status IN (1, 2)
                             AND o2.order_type = 0),
                            (SELECT MIN(o2.order_date) 
                             FROM orders o2 
                             WHERE o2.member_id = m.id
                             AND o2.tenant_id = @TenantId 
                             AND o2.order_date BETWEEN @StartDate AND @EndDate
                             AND o2.order_status IN (1, 2)
                             AND o2.order_type = 0)
                        ) / 365.0 AS number_year_continue_is_member
                    FROM orders o
                    INNER JOIN gym_daily gd ON gd.order_id = o.id
                    LEFT JOIN members m ON m.id = o.member_id
                    WHERE o.tenant_id = @TenantId
                    AND o.order_date BETWEEN @StartDate AND @EndDate
                    AND o.order_status IN (1, 2)
                    AND o.order_type = 0
                )
                SELECT 
                    month_year,
                    id_customer,
                    name_customer,
                    number_year,
                    type_package,
                    number_year_continue_is_member
                FROM RankedOrders
                WHERE rn = 1
                AND (@FromTypeMember IS NULL OR number_year >= @FromTypeMember)
                AND (@ToTypeMember IS NULL OR number_year <= @ToTypeMember)
                AND (@FromNumberYearContinueIsMember IS NULL OR number_year_continue_is_member >= @FromNumberYearContinueIsMember)
                AND (@ToNumberYearContinueIsMember IS NULL OR number_year_continue_is_member <= @ToNumberYearContinueIsMember)
                GROUP BY 
                    month_year,
                    id_customer,
                    name_customer,
                    number_year,
                    type_package,
                    number_year_continue_is_member
                ORDER BY month_year";

            countQuery = @"
                WITH RankedOrders AS (
                    SELECT 
                        m.id AS id_customer,
                        ROW_NUMBER() OVER (PARTITION BY m.id ORDER BY 
                            CASE 
                                WHEN o.is_active = 0 
                                THEN ((o.number_month + o.promotion_number_month) * 30 + (o.number_day + o.promotion_number_day)) / 365.0
                                ELSE (DATEDIFF(o.expire_date, o.begin_date) - 
                                      COALESCE((
                                          SELECT SUM(fz.number_day_freeze)
                                          FROM order_freeze fz 
                                          WHERE fz.order_id = o.id AND fz.is_active = 1 
                                          GROUP BY fz.order_id
                                      ), 0) + 1) / 365.0 
                            END DESC
                        ) AS rn,
                        DATEDIFF(
                            (SELECT MAX(o2.order_date) 
                             FROM orders o2 
                             WHERE o2.member_id = m.id 
                             AND o2.tenant_id = @TenantId 
                             AND o2.order_date BETWEEN @StartDate AND @EndDate
                             AND o2.order_status IN (1, 2)
                             AND o2.order_type = 0),
                            (SELECT MIN(o2.order_date) 
                             FROM orders o2 
                             WHERE o2.member_id = m.id
                             AND o2.tenant_id = @TenantId 
                             AND o2.order_date BETWEEN @StartDate AND @EndDate
                             AND o2.order_status IN (1, 2)
                             AND o2.order_type = 0)
                        ) / 365.0 AS number_year_continue_is_member,
                        CASE 
                            WHEN o.is_active = 0 
                            THEN ((o.number_month + o.promotion_number_month) * 30 + (o.number_day + o.promotion_number_day)) / 365.0
                            ELSE (DATEDIFF(o.expire_date, o.begin_date) - 
                                  COALESCE((
                                      SELECT SUM(fz.number_day_freeze)
                                      FROM order_freeze fz 
                                      WHERE fz.order_id = o.id AND fz.is_active = 1 
                                      GROUP BY fz.order_id
                                  ), 0) + 1) / 365.0 
                        END AS number_year
                    FROM orders o
                    INNER JOIN gym_daily gd ON gd.order_id = o.id
                    LEFT JOIN members m ON m.id = o.member_id
                    WHERE o.tenant_id = @TenantId
                    AND o.order_date BETWEEN @StartDate AND @EndDate
                    AND o.order_status IN (1, 2)
                    AND o.order_type = 0
                )
                SELECT COUNT(DISTINCT id_customer)
                FROM RankedOrders
                WHERE rn = 1
                AND (@FromTypeMember IS NULL OR number_year >= @FromTypeMember)
                AND (@ToTypeMember IS NULL OR number_year <= @ToTypeMember)
                AND (@FromNumberYearContinueIsMember IS NULL OR number_year_continue_is_member >= @FromNumberYearContinueIsMember)
                AND (@ToNumberYearContinueIsMember IS NULL OR number_year_continue_is_member <= @ToNumberYearContinueIsMember)";
        }

        /* Execute queries */
        var dataList = await _dbConnection.QueryAsync<ReportTypeMemberAndSeniorMemberDtos>(query, parameters);
        var totalRecords = await _dbConnection.ExecuteScalarAsync<int>(countQuery, parameters);

        return new CustomReturnDataExcel<List<ReportTypeMemberAndSeniorMemberDtos>>
        {
            config = new Configs
            {
                template_file = "BRD_BA_bao_cao_loai_member_va_tham_nien_member.xlsx",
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
                report_name = "BÁO CÁO LOẠI MEMBER VÀ THÂM NIÊN MEMBER",
                start_date = startDate.ToString("yyyy-MM-dd"),
                end_date = endDate.ToString("yyyy-MM-dd")
            },
            data = dataList.ToList(),
        };
    }
}
