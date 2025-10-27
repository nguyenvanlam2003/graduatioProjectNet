using System.Data;
using GolfService.Application.Common.Dtos.Reports.ReportSegmentMemberByValue;
using GolfService.Application.Common.Interfaces.Reports;
using GolfService.Application.Helper.Common;
using GolfService.Share.Handler;
using Dapper;
using GolfService.Application.Common.Dtos.Reports.ReportRevenueService;
using AutoMapper.Execution;
namespace GolfService.Infrastructure.Persistence.Repositories.Reports
{
    public class ReportSegmentMemberByValueRepository : IReportSegmentMemberByValueRepositories
    {
        private readonly IDbConnection _dbConnection;
        private readonly TenantProvider _tenantProvider;

        public ReportSegmentMemberByValueRepository(IDbConnection dbConnection, TenantProvider tenantProvider)
        {
            _dbConnection = dbConnection;
            _tenantProvider = tenantProvider;
        }

        public async Task<MethodCommon.ResponseData<List<ReportSegmentMemberByValueDtos>>> GetReportSegmentMemberByValueAsync(
        List<int>? member_ids,
        string? member_name,
        decimal? level_spending, /* tổng chi tiêu(total_spending) >= level_spending */
        DateTime start_date,
        DateTime end_date,
        int page,
        int page_limit,
        CancellationToken cancellationToken)
        {
            var tenantId = await _tenantProvider.GetTenantIdAsync(cancellationToken);

            // Base SQL query
            var sqlQuery = @"
            SELECT 
                m.id AS member_id,
                m.full_name AS member_name,
                (
                    SELECT MIN(o2.order_date)
                    FROM orders o2
                    WHERE o2.tenant_id = @TenantId
                    AND o2.tenant_id IS NOT NULL
                    AND o2.member_id = o.member_id
                    AND o2.order_type = 0
                ) AS type_member,
                COALESCE(SUM(o.total_order), 0) AS revenue_member,
                COALESCE((
                    SELECT SUM(o3.total_order)
                    FROM orders o3
                    WHERE o3.tenant_id = @TenantId
                    AND o3.member_id = o.member_id
                    AND o3.order_date BETWEEN @StartDate AND @EndDate
                    AND o3.order_type IN (1, 2)
                ), 0) AS revenue_lesson,
                COALESCE((
                    SELECT SUM(cdc.order_total)
                    FROM card_daily_checkin cdc
                    INNER JOIN card_daily_enroll cde ON cde.id = cdc.card_enroll_id
                    WHERE cdc.tenant_id = @TenantId
                    AND cdc.date_time BETWEEN @StartDate AND @EndDate
                    AND (cdc.parent_id IS NULL OR cdc.parent_id = 0)
                    AND (cdc.order_id IS NULL OR cdc.order_id = 0)
                    AND cdc.member_id = o.member_id
                    AND cde.is_daily_ticket = 1
                    AND cde.is_enable = 1
                ), 0) AS revenue_service,
                COALESCE((
                    SELECT SUM(t.final_total)
                    FROM transactions t 
                    INNER JOIN customers c ON c.id = t.customer_id 
                    INNER JOIN members mb ON mb.id = c.subject_id
                    WHERE c.subject_type = 'App\\Models\\Member\\Member'
                    AND t.tenant_id = @TenantId
                    AND t.sub_type = 'sell_order'
                    AND t.status = 'final'
                    AND t.transaction_date BETWEEN @StartDate AND @EndDate
                    AND mb.id = o.member_id
                ), 0) AS revenue_purchasing_sale,
                COALESCE(
                    COALESCE(SUM(o.total_order), 0) + 
                    COALESCE((
                        SELECT SUM(o3.total_order)
                        FROM orders o3
                        WHERE o3.tenant_id = @TenantId
                        AND o3.member_id = o.member_id
                        AND o3.tenant_id IS NOT NULL
                        AND o3.order_date BETWEEN @StartDate AND @EndDate
                        AND o3.order_type IN (1, 2)
                    ), 0) + 
                    COALESCE((
                        SELECT SUM(cdc.order_total)
                        FROM card_daily_checkin cdc
                        INNER JOIN card_daily_enroll cde ON cde.id = cdc.card_enroll_id
                        WHERE cdc.tenant_id = @TenantId
                        AND cdc.date_time BETWEEN @StartDate AND @EndDate
                        AND (cdc.parent_id IS NULL OR cdc.parent_id = 0)
                        AND (cdc.order_id IS NULL OR cdc.order_id = 0)
                        AND cdc.member_id = o.member_id
                        AND cde.is_daily_ticket = 1
                        AND cde.is_enable = 1
                    ), 0) + 
                    COALESCE((
                        SELECT SUM(t.final_total)
                        FROM transactions t 
                        INNER JOIN customers c ON c.id = t.customer_id 
                        INNER JOIN members mb ON mb.id = c.subject_id
                        WHERE c.subject_type = 'App\\Models\\Member\\Member'
                        AND t.tenant_id = @TenantId
                        AND t.sub_type = 'sell_order'
                        AND t.status = 'final'
                        AND t.transaction_date BETWEEN @StartDate AND @EndDate
                        AND mb.id = o.member_id
                    ), 0), 0
                ) AS total_spending
            FROM orders o
            INNER JOIN members m ON m.id = o.member_id
            WHERE o.tenant_id = @TenantId
            AND o.tenant_id IS NOT NULL
            AND o.order_date BETWEEN @StartDate AND @EndDate
            AND o.order_type = 0
            ";

            // Dynamic conditions
            var parameters = new DynamicParameters();
            parameters.Add("TenantId", tenantId);
            parameters.Add("StartDate", start_date);
            parameters.Add("EndDate", end_date);

            // Build WHERE conditions dynamically
            var whereConditions = new List<string>();

            if (member_ids != null && member_ids.Any())
            {
                whereConditions.Add("o.member_id IN @MemberIds");
                parameters.Add("MemberIds", member_ids);
            }

            if (!string.IsNullOrEmpty(member_name))
            {
                whereConditions.Add("m.full_name LIKE @MemberName");
                parameters.Add("MemberName", $"%{member_name}%");
            }

            // Add WHERE conditions to query
            if (whereConditions.Any())
            {
                sqlQuery += " AND " + string.Join(" AND ", whereConditions);
            }

            sqlQuery += " GROUP BY o.member_id, m.full_name";

            // Add HAVING condition for level_spending
            if (level_spending.HasValue)
            {
                sqlQuery += " HAVING total_spending >= @LevelSpending";
                parameters.Add("LevelSpending", level_spending.Value);
            }

            // Count query for pagination - also needs the same WHERE conditions
            var countSql = @"
            SELECT COUNT(DISTINCT o.member_id)
            FROM orders o
            INNER JOIN members m ON m.id = o.member_id
            WHERE o.tenant_id = @TenantId
            AND o.tenant_id IS NOT NULL
            AND o.order_date BETWEEN @StartDate AND @EndDate
            AND o.order_type = 0
            ";

            // Add WHERE conditions to count query as well
            if (whereConditions.Any())
            {
                countSql += " AND " + string.Join(" AND ", whereConditions);
            }

            // Pagination
            var totalRecords = await _dbConnection.QuerySingleAsync<int>(countSql, parameters);
            var totalPages = (int)Math.Ceiling((double)totalRecords / page_limit);
            var offset = (page - 1) * page_limit;

            sqlQuery += " ORDER BY o.order_date LIMIT @Limit OFFSET @Offset";
            parameters.Add("Limit", page_limit);
            parameters.Add("Offset", offset);

            // Execute query
            var dataList = (await _dbConnection.QueryAsync<ReportSegmentMemberByValueDtos>(sqlQuery, parameters)).ToList();

            return new MethodCommon.ResponseData<List<ReportSegmentMemberByValueDtos>>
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
        public async Task<CustomReturnDataExcel<List<ReportSegmentMemberByValueDtos>>> GetReportSegmentMemberByValueExportExcelAsync(
        string topic,
        List<int>? member_ids,
        string? member_name,
        decimal? level_spending, /* tổng chi tiếu(total_spending) >= level_spending */
        DateTime start_date,
        DateTime end_date,
        CancellationToken cancellationToken
    )
        {
            var tenantId = await _tenantProvider.GetTenantIdAsync(cancellationToken);
            var tenant_code = await _tenantProvider.ExcuteGetTenantCode(tenantId, cancellationToken);

            var sqlQuery = @"
        SELECT 
            m.id AS member_id,
            m.full_name AS member_name,
            (
                SELECT MIN(o2.order_date)
                FROM orders o2
                WHERE o2.tenant_id = @TenantId
                AND o2.tenant_id IS NOT NULL
                AND o2.member_id = o.member_id
                AND o2.order_type = 0
            ) AS type_member,
            COALESCE(SUM(o.total_order), 0) AS revenue_member,
            COALESCE((
                SELECT SUM(o3.total_order)
                FROM orders o3
                WHERE o3.tenant_id = @TenantId
                AND o3.member_id = o.member_id
                AND o3.order_date BETWEEN @StartDate AND @EndDate
                AND o3.order_type IN (1, 2)
            ), 0) AS revenue_lesson,
            COALESCE((
                SELECT SUM(cdc.order_total)
                FROM card_daily_checkin cdc
                INNER JOIN card_daily_enroll cde ON cde.id = cdc.card_enroll_id
                WHERE cdc.tenant_id = @TenantId
                AND cdc.date_time BETWEEN @StartDate AND @EndDate
                AND (cdc.parent_id IS NULL OR cdc.parent_id = 0)
                AND (cdc.order_id IS NULL OR cdc.order_id = 0)
                AND cdc.member_id = o.member_id
                AND cde.is_daily_ticket = 1
                AND cde.is_enable = 1
            ), 0) AS revenue_service,
            COALESCE((
                SELECT SUM(t.final_total)
                FROM transactions t 
                INNER JOIN customers c ON c.id = t.customer_id 
                INNER JOIN members mb ON mb.id = c.subject_id
                WHERE c.subject_type = 'App\\Models\\Member\\Member'
                AND t.tenant_id = @TenantId
                AND t.sub_type = 'sell_order'
                AND t.status = 'final'
                AND t.transaction_date BETWEEN @StartDate AND @EndDate
                AND mb.id = o.member_id
            ), 0) AS revenue_purchasing_sale,
            COALESCE(
                COALESCE(SUM(o.total_order), 0) + 
                COALESCE((
                    SELECT SUM(o3.total_order)
                    FROM orders o3
                    WHERE o3.tenant_id = @TenantId
                    AND o3.member_id = o.member_id
                    AND o3.tenant_id IS NOT NULL
                    AND o3.order_date BETWEEN @StartDate AND @EndDate
                    AND o3.order_type IN (1, 2)
                ), 0) + 
                COALESCE((
                    SELECT SUM(cdc.order_total)
                    FROM card_daily_checkin cdc
                    INNER JOIN card_daily_enroll cde ON cde.id = cdc.card_enroll_id
                    WHERE cdc.tenant_id = @TenantId
                    AND cdc.date_time BETWEEN @StartDate AND @EndDate
                    AND (cdc.parent_id IS NULL OR cdc.parent_id = 0)
                    AND (cdc.order_id IS NULL OR cdc.order_id = 0)
                    AND cdc.member_id = o.member_id
                    AND cde.is_daily_ticket = 1
                    AND cde.is_enable = 1
                ), 0) + 
                COALESCE((
                    SELECT SUM(t.final_total)
                    FROM transactions t 
                    INNER JOIN customers c ON c.id = t.customer_id 
                    INNER JOIN members mb ON mb.id = c.subject_id
                    WHERE c.subject_type = 'App\\Models\\Member\\Member'
                    AND t.tenant_id = @TenantId
                    AND t.sub_type = 'sell_order'
                    AND t.status = 'final'
                    AND t.transaction_date BETWEEN @StartDate AND @EndDate
                    AND mb.id = o.member_id
                ), 0), 0
            ) AS total_spending
        FROM orders o
        INNER JOIN members m ON m.id = o.member_id
        WHERE o.tenant_id = @TenantId
        AND o.tenant_id IS NOT NULL
        AND o.order_date BETWEEN @StartDate AND @EndDate
        AND o.order_type = 0
    ";

            // Dynamic conditions
            var parameters = new DynamicParameters();
            parameters.Add("TenantId", tenantId);
            parameters.Add("StartDate", start_date);
            parameters.Add("EndDate", end_date);

            // Build WHERE conditions dynamically
            var whereConditions = new List<string>();

            if (member_ids != null && member_ids.Any())
            {
                whereConditions.Add("o.member_id IN @MemberIds");
                parameters.Add("MemberIds", member_ids);
            }

            if (!string.IsNullOrEmpty(member_name))
            {
                whereConditions.Add("m.full_name LIKE @MemberName");
                parameters.Add("MemberName", $"%{member_name}%");
            }

            // Add WHERE conditions to query
            if (whereConditions.Any())
            {
                sqlQuery += " AND " + string.Join(" AND ", whereConditions);
            }

            sqlQuery += " GROUP BY o.member_id, m.full_name";

            // Add HAVING condition for level_spending
            if (level_spending.HasValue)
            {
                sqlQuery += " HAVING total_spending >= @LevelSpending";
                parameters.Add("LevelSpending", level_spending.Value);
            }

            // Execute query
            var dataList = (await _dbConnection.QueryAsync<ReportSegmentMemberByValueDtos>(sqlQuery, parameters)).ToList();


            var fileName = $"Report_revenue_service{DateTime.UtcNow.Ticks}.xlsx";
            var filePath = $"{tenant_code}/excel/exports/{fileName}";
            return new CustomReturnDataExcel<List<ReportSegmentMemberByValueDtos>>
            {
                config = new Configs
                {
                    template_file = "BRD_BA_bao_cao_phan_khuc_member_theo_gia_tri.xlsx",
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
                    report_name = "BÁO CÁO PHÂN KHÚC MEMBER THEO GIÁ TRỊ",
                    start_date = start_date.ToString("yyyy-MM-dd"),
                    end_date = end_date.ToString("yyyy-MM-dd")
                },
                data = dataList.ToList()
            };
        }
    }
}
