using Dapper;
using GolfService.Application.Common.Dtos.Reports.ReportNumberMemberBuyCourse;
using GolfService.Application.Common.Dtos.Reports.ReportRevenueService;
using GolfService.Application.Common.Interfaces.Reports;
using GolfService.Application.Helper.Common;
using GolfService.Share.Handler;
using System.Data;
using System.Globalization;
using System.Text.RegularExpressions;
using static GolfService.Share.Handler.MethodCommon;
using static MassTransit.ValidationResultExtensions;

namespace GolfService.Infrastructure.Persistence.Repositories.Reports;
public class ReportNumberMemberBuyCourseRepository : IReportMemberBuyCourseRepositories
{
    private readonly IDbConnection _dbConnection;
    private readonly TenantProvider _tenantProvider;
    public ReportNumberMemberBuyCourseRepository(IDbConnection dbConnection, TenantProvider tenantProvider)
    {
        _dbConnection = dbConnection;
        _tenantProvider = tenantProvider;
    }

    #region view report number member buy course
    public async Task<CustomReportResponse<List<ReportNumberMemberBuyCourseDtos>>> GetListMemberBuyCourseAsync(
        int year,
        CancellationToken cancellationToken)
    {
        var tenantId = await _tenantProvider.GetTenantIdAsync(cancellationToken);

        if (year < 1900 || year > DateTime.Now.Year)
        {
            throw new BadRequestException("Invalid year provided.");
        }

        /* Calculate date range */
        var currentMonth = DateTime.Now.Month;
        var currentQuarter = (currentMonth - 1) / 3 + 1;
        var startDate = new DateTime(year, 1, 1);
        var endDate = new DateTime(year, currentMonth, DateTime.DaysInMonth(year, currentMonth));


        /* Base query parameters */
        var parameters = new
        {
            TenantId = tenantId,
            StartDate = startDate,
            EndDate = endDate,
            CurrentYear = year,
            CurrentQuarter = currentQuarter
        };

        string query;
        query = @"
                SELECT
                    DATE_FORMAT(o.order_date, '%Y-%m') AS month_year,   
                    COALESCE(COUNT(DISTINCT CASE 
                        WHEN o.order_type IN (0,1,2) THEN o.member_id
                    END), 0) AS total_customer,   
                    COALESCE((
                        SELECT COUNT(DISTINCT course_orders.member_id)
                        FROM orders course_orders
                        WHERE course_orders.tenant_id = @TenantId
                          AND DATE_FORMAT(course_orders.order_date, '%Y-%m') = DATE_FORMAT(o.order_date, '%Y-%m')
                          AND course_orders.order_type IN (1, 2)
                          AND EXISTS (
                              SELECT 1
                              FROM orders membership_orders
                              WHERE membership_orders.tenant_id = @TenantId
                                AND membership_orders.member_id = course_orders.member_id
                                AND membership_orders.order_type = 0
                                AND membership_orders.order_date < course_orders.order_date
                          )
                          AND NOT EXISTS (
                              SELECT 1
                              FROM orders prev_course_orders
                              WHERE prev_course_orders.tenant_id = @TenantId
                                AND prev_course_orders.member_id = course_orders.member_id
                                AND prev_course_orders.order_type IN (1, 2)
                                AND prev_course_orders.order_date < course_orders.order_date
                          )
                    ), 0) AS member_buy_course,  
                    COALESCE((
                        SELECT COUNT(DISTINCT course_orders.member_id)
                        FROM orders course_orders
                        WHERE course_orders.tenant_id = @TenantId
                          AND DATE_FORMAT(course_orders.order_date, '%Y-%m') = DATE_FORMAT(o.order_date, '%Y-%m')
                          AND course_orders.order_type = 0
                          AND course_orders.member_id IN (
                              SELECT DISTINCT membership_orders.member_id
                              FROM orders membership_orders
                              WHERE membership_orders.tenant_id = @TenantId
                                AND membership_orders.order_type IN (1,2)
                          )
                    ), 0) AS student_citadel_member, 
                    ROUND(
                        COALESCE((
                            SELECT COUNT(DISTINCT course_orders.member_id)
                            FROM orders course_orders
                            WHERE course_orders.tenant_id = @TenantId
                              AND DATE_FORMAT(course_orders.order_date, '%Y-%m') = DATE_FORMAT(o.order_date, '%Y-%m')
                              AND course_orders.order_type IN (1, 2)
                              AND EXISTS (
                                  SELECT 1
                                  FROM orders membership_orders
                                  WHERE membership_orders.tenant_id = @TenantId
                                    AND membership_orders.member_id = course_orders.member_id
                                    AND membership_orders.order_type = 0
                                    AND membership_orders.order_date < course_orders.order_date
                              )
                              AND NOT EXISTS (
                                  SELECT 1
                                  FROM orders prev_course_orders
                                  WHERE prev_course_orders.tenant_id = @TenantId
                                    AND prev_course_orders.member_id = course_orders.member_id
                                    AND prev_course_orders.order_type IN (1, 2)
                                    AND prev_course_orders.order_date < course_orders.order_date
                              )
                        ), 0) * 100.0 / NULLIF(COUNT(DISTINCT CASE 
                            WHEN o.order_type IN (0,1,2) THEN o.member_id
                        END), 0), 2
                    ) AS ratio_member_buy_course,
                    ROUND(
                        COALESCE((
                            SELECT COUNT(DISTINCT course_orders.member_id)
                            FROM orders course_orders
                            WHERE course_orders.tenant_id = @TenantId
                              AND DATE_FORMAT(course_orders.order_date, '%Y-%m') = DATE_FORMAT(o.order_date, '%Y-%m')
                              AND course_orders.order_type = 0
                              AND course_orders.member_id IN (
                                  SELECT DISTINCT membership_orders.member_id
                                  FROM orders membership_orders
                                  WHERE membership_orders.tenant_id = @TenantId
                                    AND membership_orders.order_type IN (1,2)
                              )
                        ), 0) * 100.0 / NULLIF(COUNT(DISTINCT CASE 
                            WHEN o.order_type IN (0,1,2) THEN o.member_id
                        END), 0), 2
                    ) AS ratio_student_citadel_member
                FROM orders o
                INNER JOIN members m ON m.id = o.member_id
                WHERE o.tenant_id = @TenantId
                  AND o.order_date BETWEEN @StartDate AND @EndDate
                  AND o.order_type IN (0,1,2)
                GROUP BY DATE_FORMAT(o.order_date, '%Y-%m')
                ORDER BY DATE_FORMAT(o.order_date, '%Y-%m')";


        /* Execute query */
        var result = (await _dbConnection.QueryAsync<ReportNumberMemberBuyCourseDtos>(
            new CommandDefinition(
                commandText: query,
                parameters: parameters,
                cancellationToken: cancellationToken
            ))).AsList();

        return new CustomReportResponse<List<ReportNumberMemberBuyCourseDtos>>
        {
            status = 200,
            message = "Get report revenue from HLV successfully",
            data = result
        };
    }

    public async Task<CustomReturnDataExcel<List<ReportNumberMemberBuyCourseDtos>>> GetListMemberBuyCourseAsync(
       string topic,
       int year,
       CancellationToken cancellationToken)
    {
        /* Check tenant id */
        var tenantId = await _tenantProvider.GetTenantIdAsync(cancellationToken);
        var tenant_code = await _tenantProvider.ExcuteGetTenantCode(tenantId, cancellationToken);
        if (year < 1900 || year > DateTime.Now.Year)
        {
            throw new BadRequestException("Invalid year provided.");
        }

        /* Calculate date range */
        var currentMonth = DateTime.Now.Month;
        var currentQuarter = (currentMonth - 1) / 3 + 1;
        var startDate = new DateTime(year, 1, 1);
        var endDate = new DateTime(year, currentMonth, DateTime.DaysInMonth(year, currentMonth));


        /* Base query parameters */
        var parameters = new
        {
            TenantId = tenantId,
            StartDate = startDate,
            EndDate = endDate,
            CurrentYear = year,
            CurrentQuarter = currentQuarter
        };

        string query;
        query = @"
                SELECT
                    DATE_FORMAT(o.order_date, '%Y-%m') AS month_year,   
                    COALESCE(COUNT(DISTINCT CASE 
                        WHEN o.order_type IN (0,1,2) THEN o.member_id
                    END), 0) AS total_customer,   
                    COALESCE((
                        SELECT COUNT(DISTINCT course_orders.member_id)
                        FROM orders course_orders
                        WHERE course_orders.tenant_id = @TenantId
                          AND DATE_FORMAT(course_orders.order_date, '%Y-%m') = DATE_FORMAT(o.order_date, '%Y-%m')
                          AND course_orders.order_type IN (1, 2)
                          AND EXISTS (
                              SELECT 1
                              FROM orders membership_orders
                              WHERE membership_orders.tenant_id = @TenantId
                                AND membership_orders.member_id = course_orders.member_id
                                AND membership_orders.order_type = 0
                                AND membership_orders.order_date < course_orders.order_date
                          )
                          AND NOT EXISTS (
                              SELECT 1
                              FROM orders prev_course_orders
                              WHERE prev_course_orders.tenant_id = @TenantId
                                AND prev_course_orders.member_id = course_orders.member_id
                                AND prev_course_orders.order_type IN (1, 2)
                                AND prev_course_orders.order_date < course_orders.order_date
                          )
                    ), 0) AS member_buy_course,  
                    COALESCE((
                        SELECT COUNT(DISTINCT course_orders.member_id)
                        FROM orders course_orders
                        WHERE course_orders.tenant_id = @TenantId
                          AND DATE_FORMAT(course_orders.order_date, '%Y-%m') = DATE_FORMAT(o.order_date, '%Y-%m')
                          AND course_orders.order_type = 0
                          AND course_orders.member_id IN (
                              SELECT DISTINCT membership_orders.member_id
                              FROM orders membership_orders
                              WHERE membership_orders.tenant_id = @TenantId
                                AND membership_orders.order_type IN (1,2)
                          )
                    ), 0) AS student_citadel_member, 
                    ROUND(
                        COALESCE((
                            SELECT COUNT(DISTINCT course_orders.member_id)
                            FROM orders course_orders
                            WHERE course_orders.tenant_id = @TenantId
                              AND DATE_FORMAT(course_orders.order_date, '%Y-%m') = DATE_FORMAT(o.order_date, '%Y-%m')
                              AND course_orders.order_type IN (1, 2)
                              AND EXISTS (
                                  SELECT 1
                                  FROM orders membership_orders
                                  WHERE membership_orders.tenant_id = @TenantId
                                    AND membership_orders.member_id = course_orders.member_id
                                    AND membership_orders.order_type = 0
                                    AND membership_orders.order_date < course_orders.order_date
                              )
                              AND NOT EXISTS (
                                  SELECT 1
                                  FROM orders prev_course_orders
                                  WHERE prev_course_orders.tenant_id = @TenantId
                                    AND prev_course_orders.member_id = course_orders.member_id
                                    AND prev_course_orders.order_type IN (1, 2)
                                    AND prev_course_orders.order_date < course_orders.order_date
                              )
                        ), 0) * 100.0 / NULLIF(COUNT(DISTINCT CASE 
                            WHEN o.order_type IN (0,1,2) THEN o.member_id
                        END), 0), 2
                    ) AS ratio_member_buy_course,
                    ROUND(
                        COALESCE((
                            SELECT COUNT(DISTINCT course_orders.member_id)
                            FROM orders course_orders
                            WHERE course_orders.tenant_id = @TenantId
                              AND DATE_FORMAT(course_orders.order_date, '%Y-%m') = DATE_FORMAT(o.order_date, '%Y-%m')
                              AND course_orders.order_type = 0
                              AND course_orders.member_id IN (
                                  SELECT DISTINCT membership_orders.member_id
                                  FROM orders membership_orders
                                  WHERE membership_orders.tenant_id = @TenantId
                                    AND membership_orders.order_type IN (1,2)
                              )
                        ), 0) * 100.0 / NULLIF(COUNT(DISTINCT CASE 
                            WHEN o.order_type IN (0,1,2) THEN o.member_id
                        END), 0), 2
                    ) AS ratio_student_citadel_member
                FROM orders o
                INNER JOIN members m ON m.id = o.member_id
                WHERE o.tenant_id = @TenantId
                  AND o.order_date BETWEEN @StartDate AND @EndDate
                  AND o.order_type IN (0,1,2)
                GROUP BY DATE_FORMAT(o.order_date, '%Y-%m')
                ORDER BY DATE_FORMAT(o.order_date, '%Y-%m')";


        /* Execute query */
        var result = (await _dbConnection.QueryAsync<ReportNumberMemberBuyCourseDtos>(
            new CommandDefinition(
                commandText: query,
                parameters: parameters,
                cancellationToken: cancellationToken
            ))).AsList();


        var fileName = $"Report_service_customer_odd_{DateTime.UtcNow.Ticks}.xlsx";
        var filePath = tenant_code + "/excel/exports/" + fileName;
        return new CustomReturnDataExcel<List<ReportNumberMemberBuyCourseDtos>>
        {
            config = new Configs
            {
                template_file = "BRD_BA_bao_cao_so_luong_number_mua_khoa_hoc.xlsx",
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
                report_name = "BÁO CÁO SỐ LƯƠNG THÀNH VIÊN MUA KHOA HỌC",
                start_date = startDate.ToString("yyyy-MM-dd"),
                end_date = endDate.ToString("yyyy-MM-dd"),
            },
            data = result
        };
    }
    #endregion


    #region view report number member buy course reverse

    public async Task<MethodCommon.ResponseData<List<BothReportNumberMemberBuyCourseReverseDtos>>> GetListNumberMemberBuyCourseReverse(
        int action,
        string? by_month,
        int page,
        int page_limit,
        CancellationToken cancellationToken)
    {
        /* Check tenant ID */
        var tenantId = await _tenantProvider.GetTenantIdAsync(cancellationToken);

        /* Validate inputs */
        if (string.IsNullOrWhiteSpace(by_month))
        {
            throw new BadRequestException("by_month cannot be empty");
        }

        if (page <= 0)
        {
            throw new BadRequestException("page must be greater than 0");
        }

        if (page_limit <= 0)
        {
            throw new BadRequestException("page_limit must be greater than 0");
        }

        /* Parse by_month */
        if (!Regex.IsMatch(by_month, @"^\d{4}-\d{2}$"))
        {
            throw new BadRequestException("by_month must be in format YYYY-MM (e.g., 2025-07)");
        }

        if (!DateTime.TryParseExact(by_month, "yyyy-MM", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime startDate))
        {
            throw new BadRequestException("Invalid by_month format");
        }

        /* Base query parameters */
        var parameters = new
        {
            TenantId = tenantId,
            ByMonth = by_month,
            Offset = (page - 1) * page_limit,
            PageLimit = page_limit
        };

        string query = action == 1 ? @"
                SELECT 
                    DATE_FORMAT(o.order_date, '%Y-%m') AS month_year,
                    o.member_id AS member_id,
                    COALESCE(m.full_name, '') AS member_name
                FROM orders o
                INNER JOIN members m ON m.id = o.member_id
                WHERE o.tenant_id = @TenantId
                  AND DATE_FORMAT(o.order_date, '%Y-%m') = @ByMonth
                  AND o.order_type IN (1, 2)
                  AND EXISTS (
                      SELECT 1
                      FROM orders membership_orders
                      WHERE membership_orders.tenant_id = @TenantId
                        AND membership_orders.member_id = o.member_id
                        AND membership_orders.order_type = 0
                        AND membership_orders.order_date < o.order_date
                  )
                  AND NOT EXISTS (
                      SELECT 1
                      FROM orders prev_course_orders
                      WHERE prev_course_orders.tenant_id = @TenantId
                        AND prev_course_orders.member_id = o.member_id
                        AND prev_course_orders.order_type IN (1, 2)
                        AND prev_course_orders.order_date < o.order_date
                  )
                ORDER BY o.order_date, m.full_name
                LIMIT @PageLimit OFFSET @Offset;
                
                SELECT COUNT(*) AS total
                FROM orders o
                WHERE o.tenant_id = @TenantId
                  AND DATE_FORMAT(o.order_date, '%Y-%m') = @ByMonth
                  AND o.order_type IN (1, 2)
                  AND EXISTS (
                      SELECT 1
                      FROM orders membership_orders
                      WHERE membership_orders.tenant_id = @TenantId
                        AND membership_orders.member_id = o.member_id
                        AND membership_orders.order_type = 0
                        AND membership_orders.order_date < o.order_date
                  )
                  AND NOT EXISTS (
                      SELECT 1
                      FROM orders prev_course_orders
                      WHERE prev_course_orders.tenant_id = @TenantId
                        AND prev_course_orders.member_id = o.member_id
                        AND prev_course_orders.order_type IN (1, 2)
                        AND prev_course_orders.order_date < o.order_date
                  );"
            : @"
                SELECT DISTINCT
                    DATE_FORMAT(o.order_date, '%Y-%m') AS month_year,
                    o.member_id AS member_id,
                    COALESCE(m.full_name, '') AS member_name
                FROM orders o
                INNER JOIN members m ON m.id = o.member_id
                WHERE o.tenant_id = @TenantId
                  AND DATE_FORMAT(o.order_date, '%Y-%m') = @ByMonth
                  AND o.order_type = 0
                  AND o.member_id IN (
                      SELECT DISTINCT membership_orders.member_id
                      FROM orders membership_orders
                      WHERE membership_orders.tenant_id = @TenantId
                        AND membership_orders.order_type IN (1, 2)
                  )
                ORDER BY o.order_date, m.full_name
                LIMIT @PageLimit OFFSET @Offset;
                
                SELECT COUNT(DISTINCT o.member_id) AS total
                FROM orders o
                WHERE o.tenant_id = @TenantId
                  AND DATE_FORMAT(o.order_date, '%Y-%m') = @ByMonth
                  AND o.order_type = 0
                  AND o.member_id IN (
                      SELECT DISTINCT membership_orders.member_id
                      FROM orders membership_orders
                      WHERE membership_orders.tenant_id = @TenantId
                        AND membership_orders.order_type IN (1, 2)
                  );";

        /* Execute query */
        if (_dbConnection.State != ConnectionState.Open)
        {
            _dbConnection.Open();
        }

        var multi = await _dbConnection.QueryMultipleAsync(
            new CommandDefinition(
                commandText: query,
                parameters: parameters,
                cancellationToken: cancellationToken
            ));

        var result = (await multi.ReadAsync<BothReportNumberMemberBuyCourseReverseDtos>()).ToList();
        var total = await multi.ReadSingleAsync<int>();

        /* Prepare response */
        var response = new MethodCommon.ResponseData<List<BothReportNumberMemberBuyCourseReverseDtos>>
        {
            meta = new MethodCommon.Meta
            {
                pagination = new MethodCommon.PaginatedData(
                    total: total,
                    count: result.Count,
                    per_page: page_limit,
                    current_page: page,
                    total_pages: (int)Math.Ceiling((double)total / page_limit)
                ),
                status_code = 200,
                message = "Success"
            },
            data = result,
            recordsFiltered = total,
            recordsTotal = total
        };

        return response;
    }
    #endregion
}
