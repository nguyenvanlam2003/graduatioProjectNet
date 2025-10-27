using System.Data;
using GolfService.Application.Common.Dtos.Reports.ReportProgramPromotion;
using GolfService.Application.Common.Interfaces.Reports;
using GolfService.Application.Helper.Common;
using GolfService.Share.Handler;
using Dapper;
using GolfService.Application.Common.Dtos.Reports.ReportRevenueService;
namespace GolfService.Infrastructure.Persistence.Repositories.Reports;

public class ReportProgramPromotionRepository : IReportProgramPromotionRepositories
{
    private readonly IDbConnection _dbConnection;
    private readonly TenantProvider _tenantProvider;

    public ReportProgramPromotionRepository(IDbConnection dbConnection, TenantProvider tenantProvider)
    {
        _dbConnection = dbConnection;
        _tenantProvider = tenantProvider;
    }

    public async Task<MethodCommon.ResponseData<List<ReportProgramPromotionDtos>>> ReportProgramPromotionAsync(
       int year,
       List<int>? promotionIds,
       int page,
       int page_limit,
       CancellationToken cancellationToken
       )
    {
        var tenantId = await _tenantProvider.GetTenantIdAsync(cancellationToken);

        if (year < 1900 || year > DateTime.Now.Year)
        {
            throw new BadRequestException("year must be greater than 1900 and less than or equal to current year");
        }

        if (page < 1 || page_limit < 1)
        {
            throw new BadRequestException("page and page_limit must be greater than 0");
        }

        /* Build base query */
        var baseQuery = @"
            SELECT 
                MIN(DATE_FORMAT(o.order_date, '%Y-%m-%d')) AS start_date,
                MAX(DATE_FORMAT(o.order_date, '%Y-%m-%d')) AS end_date,
                p.id AS id_promotion,
                p.name AS name_promotion,
                COALESCE(COUNT(o.id), 0) AS number_join,
                COALESCE(SUM(o.total_order), 0) AS increase_revenue,
                COALESCE(SUM(o.total_order_discount * p.f_discount / 100 + p.m_discount), 0) AS expense_promotion
            FROM orders o
            INNER JOIN promotions p ON p.id = o.promotion_id
            WHERE o.tenant_id = @tenantId
            AND o.order_date BETWEEN @startDate AND @endDate";

        /* Add promotion filter if provided */
        if (promotionIds != null && promotionIds.Any())
        {
            baseQuery += " AND p.id IN @promotionIds";
        }

        baseQuery += @"
            GROUP BY p.id, p.name
            ORDER BY start_date, p.name";

        /* Count query for pagination */
        var countQuery = @"
            SELECT COUNT(DISTINCT p.id)
            FROM orders o
            INNER JOIN promotions p ON p.id = o.promotion_id
            WHERE o.tenant_id = @tenantId
            AND o.order_date BETWEEN @startDate AND @endDate";

        if (promotionIds != null && promotionIds.Any())
        {
            countQuery += " AND p.id IN @promotionIds";
        }

        /* Add pagination to main query */
        var offset = (page - 1) * page_limit;
        var paginatedQuery = baseQuery + $" LIMIT {page_limit} OFFSET {offset}";

        /* Parameters */
        var startDate = new DateTime(year, 1, 1).ToString("yyyy-MM-dd");
        var endDate = new DateTime(year, 12, 31).ToString("yyyy-MM-dd");

        var parameters = new
        {
            tenantId = tenantId,
            startDate = startDate,
            endDate = endDate,
            promotionIds = promotionIds
        };

        var totalRecords = await _dbConnection.QuerySingleAsync<int>(countQuery, parameters);
        var result = await _dbConnection.QueryAsync<ReportProgramPromotionDtos>(paginatedQuery, parameters);

        var totalPages = (int)Math.Ceiling((double)totalRecords / page_limit);

        return new MethodCommon.ResponseData<List<ReportProgramPromotionDtos>>
        {
            meta = new MethodCommon.Meta
            {
                status_code = 200,
                pagination = new MethodCommon.PaginatedData(totalRecords, totalPages, page_limit, page, result.Count()),
                message = "Success",
            },
            data = result.ToList()
        };
    }

    public async Task<CustomReturnDataExcel<List<ReportProgramPromotionDtos>>> ReportProgramPromotionExportExcelAsync(
    string topic,
    int year,
    List<int>? promotionIds,
    CancellationToken cancellationToken
    )
    {
        /* Check tenant id */
        var tenantId = await _tenantProvider.GetTenantIdAsync(cancellationToken);
        var tenant_code = await _tenantProvider.ExcuteGetTenantCode(tenantId, cancellationToken);

        if (year < 1900 || year > DateTime.Now.Year)
        {
            throw new BadRequestException("year must be greater than 1900 and less than or equal to current year");
        }

        /* Build base query */
        var baseQuery = @"
        SELECT 
            MIN(DATE_FORMAT(o.order_date, '%Y-%m-%d')) AS start_date,
            MAX(DATE_FORMAT(o.order_date, '%Y-%m-%d')) AS end_date,
            p.id AS id_promotion,
            p.name AS name_promotion,
            COALESCE(COUNT(o.id), 0) AS number_join,
            COALESCE(SUM(o.total_order), 0) AS increase_revenue,
            COALESCE(SUM(o.total_order_discount * p.f_discount / 100 + p.m_discount), 0) AS expense_promotion
        FROM orders o
        INNER JOIN promotions p ON p.id = o.promotion_id
        WHERE o.tenant_id = @tenantId
        AND o.order_date BETWEEN @startDate AND @endDate";

        /* Add promotion filter if provided */
        if (promotionIds != null && promotionIds.Any())
        {
            baseQuery += " AND p.id IN @promotionIds";
        }

        baseQuery += @"
        GROUP BY p.id, p.name
        ORDER BY start_date, p.name";

        /* Parameters */
        var startDate = new DateTime(year, 1, 1);
        var endDate = new DateTime(year, 12, 31);

        var parameters = new
        {
            tenantId = tenantId,
            startDate = startDate,
            endDate = endDate,
            promotionIds = promotionIds
        };

        /* Execute query */
        var result = await _dbConnection.QueryAsync<ReportProgramPromotionDtos>(baseQuery, parameters);

        var fileName = $"Report_program_promotion_{DateTime.UtcNow.Ticks}.xlsx";
        var filePath = $"{tenant_code}/excel/exports/{fileName}";

        return new CustomReturnDataExcel<List<ReportProgramPromotionDtos>>
        {
            config = new Configs
            {
                template_file = "BRD_BA_bao_cao_program_promotion.xlsx",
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
                report_name = "BÁO CÁO CHƯƠNG TRÌNH KHUYẾN MÃI",
                start_date = startDate.ToString("yyyy-MM-dd"),
                end_date = endDate.ToString("yyyy-MM-dd"),
            },
            data = result.ToList()
        };
    }
}
