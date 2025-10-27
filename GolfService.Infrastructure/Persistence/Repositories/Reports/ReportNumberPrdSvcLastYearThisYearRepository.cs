using System.Data;
using GolfService.Application.Common.Dtos.Reports.ReportNumberProductLastYearThisYear;
using GolfService.Application.Common.Interfaces.Reports;
using GolfService.Application.Helper.Common;
using GolfService.Share.Handler;
using Dapper;
using GolfService.Application.Common.Dtos.Reports.ReportRevenueService;

namespace GolfService.Infrastructure.Persistence.Repositories.Reports;
public class ReportNumberPrdSvcLastYearThisYearRepository : IReportNumberPrdSvcLastYearThisYearRepositories
{
    private readonly IDbConnection _dbConnection;
    private readonly TenantProvider _tenantProvider;

    public ReportNumberPrdSvcLastYearThisYearRepository(IDbConnection dbConnection, TenantProvider tenantProvider)
    {
        _dbConnection = dbConnection;
        _tenantProvider = tenantProvider;
    }

    public async Task<MethodCommon.ResponseData<List<ReportNumberProductLastYearThisYearDtos>>> ReportNumberProductLastYearThisYearAsync(
        List<int>? type_prd_svc_ids,
        int year,
        int page,
        int page_limit,
        CancellationToken cancellationToken)
    {
        var tenantId = await _tenantProvider.GetTenantIdAsync(cancellationToken);
        var lastYear = year - 1;
        var skip = (page - 1) * page_limit;

        var query = @"
            SELECT 
                DATE_FORMAT(o.order_date, '%Y') AS year,
                o.table_price_id AS service_id,
                tp.name AS type_services,
                COALESCE(COUNT(o.id), 0) AS number_sell_this_year,
                COALESCE((
                    SELECT COUNT(o2.id)
                    FROM orders o2 
                    WHERE o2.tenant_id = @TenantId 
                    AND o2.table_price_id = o.table_price_id
                    AND o2.order_date BETWEEN @LastYearStart AND @LastYearEnd
                ), 0) AS number_sell_last_year,
                CASE 
                    WHEN COALESCE((
                        SELECT COUNT(o2.id)
                        FROM orders o2 
                        WHERE o2.tenant_id = @TenantId 
                        AND o2.table_price_id = o.table_price_id
                        AND o2.order_date BETWEEN @LastYearStart AND @LastYearEnd
                    ), 0) = 0 THEN NULL
                    ELSE ROUND(
                        (COALESCE(COUNT(o.id), 0) - COALESCE((
                            SELECT COUNT(o2.id)
                            FROM orders o2 
                            WHERE o2.tenant_id = @TenantId 
                            AND o2.table_price_id = o.table_price_id
                            AND o2.order_date BETWEEN @LastYearStart AND @LastYearEnd
                        ), 0)) * 100.0 / NULLIF((
                            SELECT COUNT(o2.id)
                            FROM orders o2 
                            WHERE o2.tenant_id = @TenantId 
                            AND o2.table_price_id = o.table_price_id
                            AND o2.order_date BETWEEN @LastYearStart AND @LastYearEnd
                        ), 0), 2
                    )
                END AS growth
            FROM orders o
            INNER JOIN tableprices tp ON tp.id = o.table_price_id
            WHERE o.tenant_id = @TenantId
            AND o.table_price_id IS NOT NULL 
            AND o.order_date BETWEEN @ThisYearStart AND @ThisYearEnd
            {0}
            GROUP BY o.table_price_id, tp.name
            ORDER BY COUNT(o.id)
            LIMIT @PageLimit OFFSET @Skip";

        var parameters = new
        {
            TenantId = tenantId,
            ThisYearStart = $"{year}-01-01",
            ThisYearEnd = $"{year}-12-31",
            LastYearStart = $"{lastYear}-01-01",
            LastYearEnd = $"{lastYear}-12-31",
            TypePrdSvcIds = type_prd_svc_ids ?? new List<int>(),
            PageLimit = page_limit,
            Skip = skip
        };

        string finalQuery = type_prd_svc_ids != null && type_prd_svc_ids.Any()
            ? string.Format(query, "AND o.table_price_id IN @TypePrdSvcIds")
            : string.Format(query, "");

        var result = await _dbConnection.QueryAsync<ReportNumberProductLastYearThisYearDtos>(finalQuery, parameters);

        var totalRecordsQuery = @"
            SELECT COUNT(DISTINCT o.table_price_id)
            FROM orders o
            WHERE o.tenant_id = @TenantId
            AND o.table_price_id IS NOT NULL 
            AND o.order_date BETWEEN @ThisYearStart AND @ThisYearEnd
            {0}";

        var totalRecordsParameters = new
        {
            TenantId = tenantId,
            ThisYearStart = $"{year}-01-01",
            ThisYearEnd = $"{year}-12-31",
            TypePrdSvcIds = type_prd_svc_ids ?? new List<int>()
        };

        totalRecordsQuery = type_prd_svc_ids != null && type_prd_svc_ids.Any()
            ? string.Format(totalRecordsQuery, "AND o.table_price_id IN @TypePrdSvcIds")
            : string.Format(totalRecordsQuery, "");

        var totalRecords = await _dbConnection.ExecuteScalarAsync<int>(totalRecordsQuery, totalRecordsParameters, commandTimeout: 30);

        var dataList = result.ToList();
        var totalPages = (int)Math.Ceiling((double)totalRecords / page_limit);

        return new MethodCommon.ResponseData<List<ReportNumberProductLastYearThisYearDtos>>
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

    public async Task<CustomReturnDataExcel<List<ReportNumberProductLastYearThisYearDtos>>> ReportNumberProductLastYearThisYearExportExcelAsync(
         string topic,
         List<int>? type_prd_svc_ids,
         int year,
         CancellationToken cancellationToken)
    {
        var tenantId = await _tenantProvider.GetTenantIdAsync(cancellationToken);
        var tenant_code = await _tenantProvider.ExcuteGetTenantCode(tenantId, cancellationToken);
        var lastYear = year - 1;
        var startDate = new DateTime(year, 1, 1);
        var endDate = new DateTime(year, 12, 31);

        var query = @"
            SELECT 
                DATE_FORMAT(o.order_date, '%Y') AS year,
                o.table_price_id AS service_id,
                tp.name AS type_services,
                COALESCE(COUNT(o.id), 0) AS number_sell_this_year,
                COALESCE((
                    SELECT COUNT(o2.id)
                    FROM orders o2 
                    WHERE o2.tenant_id = @TenantId 
                    AND o2.table_price_id = o.table_price_id
                    AND o2.order_date BETWEEN @LastYearStart AND @LastYearEnd
                ), 0) AS number_sell_last_year,
                CASE 
                    WHEN COALESCE((
                        SELECT COUNT(o2.id)
                        FROM orders o2 
                        WHERE o2.tenant_id = @TenantId 
                        AND o2.table_price_id = o.table_price_id
                        AND o2.order_date BETWEEN @LastYearStart AND @LastYearEnd
                    ), 0) = 0 THEN NULL
                    ELSE ROUND(
                        (COALESCE(COUNT(o.id), 0) - COALESCE((
                            SELECT COUNT(o2.id)
                            FROM orders o2 
                            WHERE o2.tenant_id = @TenantId 
                            AND o2.table_price_id = o.table_price_id
                            AND o2.order_date BETWEEN @LastYearStart AND @LastYearEnd
                        ), 0)) * 100.0 / NULLIF((
                            SELECT COUNT(o2.id)
                            FROM orders o2 
                            WHERE o2.tenant_id = @TenantId 
                            AND o2.table_price_id = o.table_price_id
                            AND o2.order_date BETWEEN @LastYearStart AND @LastYearEnd
                        ), 0), 2
                    )
                END AS growth
            FROM orders o
            INNER JOIN tableprices tp ON tp.id = o.table_price_id
            WHERE o.tenant_id = @TenantId
            AND o.table_price_id IS NOT NULL 
            AND o.order_date BETWEEN @ThisYearStart AND @ThisYearEnd
            {0}
            GROUP BY o.table_price_id, tp.name
            ORDER BY COUNT(o.id)";

        var parameters = new
        {
            TenantId = tenantId,
            ThisYearStart = $"{year}-01-01",
            ThisYearEnd = $"{year}-12-31",
            LastYearStart = $"{lastYear}-01-01",
            LastYearEnd = $"{lastYear}-12-31",
            TypePrdSvcIds = type_prd_svc_ids ?? new List<int>()
        };

        string finalQuery = type_prd_svc_ids != null && type_prd_svc_ids.Any()
            ? string.Format(query, "AND o.table_price_id IN @TypePrdSvcIds")
            : string.Format(query, "");

        var result = await _dbConnection.QueryAsync<ReportNumberProductLastYearThisYearDtos>(finalQuery, parameters);

        var fileName = $"Report_revenue_service{DateTime.UtcNow.Ticks}.xlsx";
        var filePath = $"{tenant_code}/excel/exports/{fileName}";

        return new CustomReturnDataExcel<List<ReportNumberProductLastYearThisYearDtos>>
        {
            config = new Configs
            {
                template_file = "BRD_BA_bao_cao_so_luong_san_pham_dich_vu_nam_truoc_va_nam_nay.xlsx",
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
                report_name = "BÁO CÁO SỐ LƯỢNG SẢN PHÂM DỊCH VỤ NĂM TRƯỚC VÀ NĂM NÀY",
                start_date = startDate.ToString("yyyy-MM-dd"),
                end_date = endDate.ToString("yyyy-MM-dd")
            },
            data = result.ToList()
        };
    }
}
