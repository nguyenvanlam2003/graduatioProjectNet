using System.Data;
using Dapper;
using GolfService.Application.Common.Dtos.Reports.ReportMeasurComboVsSingleService;
using GolfService.Application.Common.Dtos.Reports.ReportRevenueService;
using GolfService.Application.Common.Interfaces.Reports;
using GolfService.Application.Helper.Common;
using GolfService.Share.Handler;

namespace GolfService.Infrastructure.Persistence.Repositories.Reports;
public class ReportMeasurComboVsSingleServiceRepository : IReportMeasurComboVsSingleServiceRepositories
{
    private readonly IDbConnection _dbConnection;
    private readonly TenantProvider _tenantProvider;
    public ReportMeasurComboVsSingleServiceRepository(IDbConnection dbConnection, TenantProvider tenantProvider)
    {
        _dbConnection = dbConnection;
        _tenantProvider = tenantProvider;
    }

    public async Task<CustomReportResponse<List<ReportMeasurComboVsSingleServiceDtos>>> GetReportMeasurComboVsSingleServiceAsync(
        int year,
        int? by_month_or_precious,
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

        /* Base query parameters */
        var parameters = new
        {
            TenantId = tenantId,
            StartDate = startDate,
            EndDate = endDate,
        };

        /* Build query */
        string query;

        if (by_month_or_precious == 1)
        {
            query = @"
            SELECT 
                DATE_FORMAT(cdc.date_time, '%Y-%m') AS month_year,
                COUNT(CASE WHEN cdtp.order_type = 2 THEN cdc.id ELSE NULL END) AS number_combo_ticket_sell,
                COALESCE(COUNT(cdc.id), 0) AS total_number_tickket_sell,
                COALESCE((COUNT(CASE WHEN cdtp.order_type = 2 THEN cdc.id ELSE NULL END) /
                    NULLIF(COUNT(cdc.id), 0)) * 100, 0) AS combo_ticket_percentage,
                COALESCE(
                    SUM(
                        CASE 
                            WHEN cdtp.order_type = 2 
                            THEN (cdtp.price * cdc.number_of_players) - cdc.m_discount - ((cdc.order_total * cdc.f_discount) / 100)
                            ELSE 0 
                        END
                    ), 
                    0
                ) AS revenue_combo
            FROM card_daily_checkin cdc
            LEFT JOIN card_daily_tableprices cdtp ON cdtp.id = cdc.card_price_id
            INNER JOIN card_daily_enroll cde ON cde.id = cdc.card_enroll_id
            WHERE 
                cdc.date_time BETWEEN @StartDate AND @EndDate
                AND cdc.tenant_id = @TenantId
                AND (cdc.order_id IS NULL OR cdc.order_id = 0)
                AND (cdc.parent_id IS NULL OR cdc.parent_id = 0)
                AND cde.is_enable = 1
                AND cde.is_daily_ticket = 1 
            GROUP BY DATE_FORMAT(cdc.date_time, '%Y-%m')
            ORDER BY DATE_FORMAT(cdc.date_time, '%Y-%m')";
        }
        else
        {
            query = @"
            SELECT 
                CONCAT(YEAR(cdc.date_time), '-Q', QUARTER(cdc.date_time)) AS quarter_year,
                COUNT(CASE WHEN cdtp.order_type = 2 THEN cdc.id ELSE NULL END) AS number_combo_ticket_sell,
                COALESCE(COUNT(cdc.id), 0) AS total_number_tickket_sell,
                COALESCE((COUNT(CASE WHEN cdtp.order_type = 2 THEN cdc.id ELSE NULL END) /
                    NULLIF(COUNT(cdc.id), 0)) * 100, 0) AS combo_ticket_percentage,
                COALESCE(
                    SUM(
                        CASE 
                            WHEN cdtp.order_type = 2 
                            THEN (cdtp.price * cdc.number_of_players) - cdc.m_discount - ((cdc.order_total * cdc.f_discount) / 100)
                            ELSE 0 
                        END
                    ), 
                    0
                ) AS revenue_combo
            FROM card_daily_checkin cdc
            LEFT JOIN card_daily_tableprices cdtp ON cdtp.id = cdc.card_price_id
            INNER JOIN card_daily_enroll cde ON cde.id = cdc.card_enroll_id
            WHERE 
                cdc.date_time BETWEEN @StartDate AND @EndDate
                AND cdc.tenant_id = @TenantId
                AND (cdc.order_id IS NULL OR cdc.order_id = 0)
                AND (cdc.parent_id IS NULL OR cdc.parent_id = 0)
                AND cde.is_enable = 1
                AND cde.is_daily_ticket = 1 
            GROUP BY YEAR(cdc.date_time), QUARTER(cdc.date_time)
            ORDER BY YEAR(cdc.date_time), QUARTER(cdc.date_time)";
        }

        /* Execute query */
        var result = (await _dbConnection.QueryAsync<ReportMeasurComboVsSingleServiceDtos>(
            new CommandDefinition(
                commandText: query,
                parameters: parameters,
                cancellationToken: cancellationToken
            ))).AsList();

        return new CustomReportResponse<List<ReportMeasurComboVsSingleServiceDtos>>
        {
            status = 200,
            message = "Get report revenue by HLV successfully",
            data = result
        };
    }

    public async Task<CustomReturnDataExcel<List<ReportMeasurComboVsSingleServiceDtos>>> GetReportMeasurComboVsSingleServiceExportExcelAsync(
      string topic,
      int year,
      int? by_month_or_precious,
      CancellationToken cancellationToken)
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
        };

        /* Build query */
        string query;

        if (by_month_or_precious == 1)
        {
            query = @"
            SELECT 
                DATE_FORMAT(cdc.date_time, '%Y-%m') AS month_year,
                COUNT(CASE WHEN cdtp.order_type = 2 THEN cdc.id ELSE NULL END) AS number_combo_ticket_sell,
                COALESCE(COUNT(cdc.id), 0) AS total_number_tickket_sell,
                COALESCE((COUNT(CASE WHEN cdtp.order_type = 2 THEN cdc.id ELSE NULL END) /
                    NULLIF(COUNT(cdc.id), 0)) * 100, 0) AS combo_ticket_percentage,
                COALESCE(
                    SUM(
                        CASE 
                            WHEN cdtp.order_type = 2 
                            THEN (cdtp.price * cdc.number_of_players) - cdc.m_discount - ((cdc.order_total * cdc.f_discount) / 100)
                            ELSE 0 
                        END
                    ), 
                    0
                ) AS revenue_combo
            FROM card_daily_checkin cdc
            LEFT JOIN card_daily_tableprices cdtp ON cdtp.id = cdc.card_price_id
            INNER JOIN card_daily_enroll cde ON cde.id = cdc.card_enroll_id
            WHERE 
                cdc.date_time BETWEEN @StartDate AND @EndDate
                AND cdc.tenant_id = @TenantId
                AND (cdc.order_id IS NULL OR cdc.order_id = 0)
                AND (cdc.parent_id IS NULL OR cdc.parent_id = 0)
                AND cde.is_enable = 1
                AND cde.is_daily_ticket = 1 
            GROUP BY DATE_FORMAT(cdc.date_time, '%Y-%m')
            ORDER BY DATE_FORMAT(cdc.date_time, '%Y-%m')";
        }
        else
        {
            query = @"
            SELECT 
                CONCAT(YEAR(cdc.date_time), '-Q', QUARTER(cdc.date_time)) AS quarter_year,
                COUNT(CASE WHEN cdtp.order_type = 2 THEN cdc.id ELSE NULL END) AS number_combo_ticket_sell,
                COALESCE(COUNT(cdc.id), 0) AS total_number_tickket_sell,
                COALESCE((COUNT(CASE WHEN cdtp.order_type = 2 THEN cdc.id ELSE NULL END) /
                    NULLIF(COUNT(cdc.id), 0)) * 100, 0) AS combo_ticket_percentage,
                COALESCE(
                    SUM(
                        CASE 
                            WHEN cdtp.order_type = 2 
                            THEN (cdtp.price * cdc.number_of_players) - cdc.m_discount - ((cdc.order_total * cdc.f_discount) / 100)
                            ELSE 0 
                        END
                    ), 
                    0
                ) AS revenue_combo
            FROM card_daily_checkin cdc
            LEFT JOIN card_daily_tableprices cdtp ON cdtp.id = cdc.card_price_id
            INNER JOIN card_daily_enroll cde ON cde.id = cdc.card_enroll_id
            WHERE 
                cdc.date_time BETWEEN @StartDate AND @EndDate
                AND cdc.tenant_id = @TenantId
                AND (cdc.order_id IS NULL OR cdc.order_id = 0)
                AND (cdc.parent_id IS NULL OR cdc.parent_id = 0)
                AND cde.is_enable = 1
                AND cde.is_daily_ticket = 1 
            GROUP BY YEAR(cdc.date_time), QUARTER(cdc.date_time)
            ORDER BY YEAR(cdc.date_time), QUARTER(cdc.date_time)";
        }

        /* Execute query */
        var result = (await _dbConnection.QueryAsync<ReportMeasurComboVsSingleServiceDtos>(
            new CommandDefinition(
                commandText: query,
                parameters: parameters,
                cancellationToken: cancellationToken
            ))).AsList();

        var fileName = $"Report_measur_combo_vs_signel_service_{DateTime.UtcNow.Ticks}.xlsx";
        var filePath = tenant_code + "/excel/exports/" + fileName;
        return new CustomReturnDataExcel<List<ReportMeasurComboVsSingleServiceDtos>>
        {
            config = new Configs
            {
                template_file = "BRD_BA_bao_cao_do_luong_hieu_qua_goi_combo_so_vs_dich_vu_don_le.xlsx",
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
                report_name = "BÁO CÁO ĐO LƯỜNG HIỆU QUẢ BÁN GÓI COMBO SO VỚI DỊCH ĐƠN LẺ",
                start_date = startDate.ToString("yyyy-MM-dd"),
                end_date = endDate.ToString("yyyy-MM-dd"),
            },
            data = result
        };
    }
}
