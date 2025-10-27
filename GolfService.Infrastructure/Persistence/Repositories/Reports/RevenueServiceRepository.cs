using System.Data;
using Dapper;
using GolfService.Application.Common.Dtos.Reports.ReportRevenueService;
using GolfService.Application.Common.Interfaces.Reports;
using GolfService.Application.Helper.Common;
using GolfService.Domain.Entities.UserEntity;
using GolfService.Share.Handler;

namespace GolfService.Infrastructure.Persistence.Repositories.Reports
{
    public class RevenueServiceRepository : IRevenueServiceRepositories
    {
        private readonly IDbConnection _dbConnection;
        private readonly TenantProvider _tenantProvider;

        public RevenueServiceRepository(IDbConnection dbConnection, TenantProvider tenantProvider)
        {
            _dbConnection = dbConnection;
            _tenantProvider = tenantProvider;
        }

        #region report revenue service repositories
        public async Task<CustomReportResponse<List<ReportRevenueServiceResponse>>> ReportRevenueServiceRepositoriesAsync(
    int year,
    int by_month_or_quarter, /* 1 là theo tháng | 2 là theo quý */
    CancellationToken cancellationToken)
        {
            /* check tenant id */
            var tenantId = await _tenantProvider.GetTenantIdAsync(cancellationToken);

            if (by_month_or_quarter != 1 && by_month_or_quarter != 2)
            {
                throw new BadRequestException("by_month_or_quarter must be either 1 (month) or 2 (quarter).");
            }

            if (year < 1900 || year > DateTime.Now.Year)
            {
                throw new BadRequestException($"Year must be between 1900 and {DateTime.Now.Year}.");
            }

            var currentMonth = DateTime.Now.Month;
            var currentQuarter = (currentMonth - 1) / 3 + 1;
            var startDate = new DateTime(year, 1, 1);
            var endDate = by_month_or_quarter == 1
                ? new DateTime(year, currentMonth, DateTime.DaysInMonth(year, currentMonth))
                : new DateTime(year, currentQuarter * 3, DateTime.DaysInMonth(year, currentQuarter * 3));

            var result = new List<ReportRevenueServiceResponse>();
            string query;

            if (by_month_or_quarter == 1)
            {
                query = @"
            WITH TimePeriods AS (
                SELECT DATE_FORMAT(month_date, '%Y-%m') AS period
                FROM (
                    SELECT DATE_FORMAT(@StartDate + INTERVAL (n - 1) MONTH, '%Y-%m-01') AS month_date
                    FROM (
                        SELECT a.N + b.N * 10 + 1 AS n
                        FROM 
                            (SELECT 0 AS N UNION SELECT 1 UNION SELECT 2 UNION SELECT 3 UNION SELECT 4 
                             UNION SELECT 5 UNION SELECT 6 UNION SELECT 7 UNION SELECT 8 UNION SELECT 9) a,
                            (SELECT 0 AS N UNION SELECT 1 UNION SELECT 2 UNION SELECT 3 UNION SELECT 4 
                             UNION SELECT 5 UNION SELECT 6 UNION SELECT 7 UNION SELECT 8 UNION SELECT 9) b
                        WHERE a.N + b.N * 10 + 1 <= @CurrentMonth
                    ) numbers
                ) m
                GROUP BY DATE_FORMAT(month_date, '%Y-%m')
            ),
            MemberRevenue AS (
                SELECT 
                    DATE_FORMAT(o.order_date, '%Y-%m') AS period,
                    COALESCE(SUM(CASE WHEN o.order_type = 0 THEN o.total_order ELSE 0 END), 0) AS member,
                    COALESCE(SUM(CASE WHEN o.order_type IN (1, 2) THEN o.total_order ELSE 0 END), 0) AS lesson_packages
                FROM orders o
                WHERE o.order_date BETWEEN @StartDate AND @EndDate
                AND o.tenant_id = @TenantId
                GROUP BY DATE_FORMAT(o.order_date, '%Y-%m')
            ),
            CheckinRevenue AS (
                SELECT 
                    DATE_FORMAT(cdc.date_time, '%Y-%m') AS period,
                    COALESCE(SUM(CASE WHEN cdc.price_for_caddie > 0 THEN cdc.price_for_caddie ELSE 0 END), 0) AS caddie,
                    COALESCE(SUM(CASE 
                        WHEN cdtp.order_type = 1
                        THEN (cdc.price* cdc.number_of_players) - cdc.m_discount - ((cdc.order_total * cdc.f_discount) / 100) 
                        ELSE 0 
                    END), 0) AS nine_hole,
                    COALESCE(SUM(CASE 
                        WHEN cdtp.order_type = 0 
                        THEN (cdc.price * cdc.number_of_players) - cdc.m_discount - ((cdc.order_total * cdc.f_discount) / 100) 
                        ELSE 0 
                    END), 0) AS trackman_range,
                    COALESCE(SUM(CASE
                        WHEN cdtp.order_type = 2
                        THEN (cdc.price * cdc.number_of_players) - cdc.m_discount - ((cdc.order_total * cdc.f_discount) / 100)
                        ELSE 0
                    END), 0) AS combo_nine_hole_and_tm,
                    COALESCE(SUM(CASE
                        WHEN cdtp.order_type IN (1, 2, 3)
                        THEN cdc.final_total
                        ELSE 0
                    END), 0) AS total_ticket_odd
                FROM card_daily_checkin cdc
                LEFT JOIN card_daily_tableprices cdtp ON cdtp.id = cdc.card_price_id
                WHERE cdc.date_time BETWEEN @StartDate AND @EndDate 
                AND (cdc.order_id IS NULL OR cdc.order_id = 0)
                AND cdc.tenant_id = @TenantId
                GROUP BY DATE_FORMAT(cdc.date_time, '%Y-%m')
            ),
            TransactionRevenue AS (
                SELECT 
                    DATE_FORMAT(t.transaction_date, '%Y-%m') AS period,
                    COALESCE(SUM(CASE WHEN tb1.transaction_id IS NOT NULL THEN t.final_total ELSE 0 END), 0) AS event,
                    COALESCE(SUM(t.final_total), 0) AS total_transaction
                FROM transactions t
                LEFT JOIN (
                    SELECT transaction_id 
                    FROM transaction_sell_lines tsl 
                    INNER JOIN products p ON tsl.product_id = p.id
                    LEFT JOIN categories cate ON cate.id = p.category_id
                    WHERE p.tenant_id = @TenantId AND cate.name = 'Event'
                    GROUP BY tsl.transaction_id
                ) tb1 ON tb1.transaction_id = t.id
                WHERE t.sub_type = 'sell_order' 
                AND t.status = 'final'
                AND t.tenant_id = @TenantId
                AND t.transaction_date BETWEEN @StartDate AND @EndDate 
                GROUP BY DATE_FORMAT(t.transaction_date, '%Y-%m')
            )
            SELECT 
                tp.period AS month_and_quarter,
                COALESCE(m.member, 0) AS member,
                COALESCE(m.lesson_packages, 0) AS lesson_packages,
                COALESCE(c.nine_hole, 0) AS nine_hole,
                COALESCE(c.trackman_range, 0) AS trackman_range,
                COALESCE(c.combo_nine_hole_and_tm, 0) AS combo_nine_hole_and_tm,
                COALESCE(c.total_ticket_odd, 0) AS total_ticket_odd,
                COALESCE(c.caddie, 0) AS caddie,
                COALESCE(t.event, 0) AS event,
                COALESCE(t.total_transaction, 0) AS total_transaction,
                COALESCE(m.member + m.lesson_packages + c.nine_hole + c.trackman_range + c.combo_nine_hole_and_tm + t.event, 0) AS total_revenue,
                COALESCE((m.member + m.lesson_packages + c.nine_hole + c.trackman_range + c.combo_nine_hole_and_tm + t.event) - 
                         (m.member + m.lesson_packages + c.nine_hole + c.trackman_range + c.combo_nine_hole_and_tm + c.caddie + t.event), 0) AS other
            FROM TimePeriods tp
            LEFT JOIN MemberRevenue m ON tp.period = m.period
            LEFT JOIN CheckinRevenue c ON tp.period = c.period
            LEFT JOIN TransactionRevenue t ON tp.period = t.period
            ORDER BY tp.period";
            }
            else
            {
                query = @"
            WITH TimePeriods AS (
                SELECT CONCAT(YEAR(month_date), '-Q', CEIL(MONTH(month_date) / 3)) AS period
                FROM (
                    SELECT DATE_FORMAT(@StartDate + INTERVAL (n - 1) MONTH, '%Y-%m-01') AS month_date
                    FROM (
                        SELECT a.N + b.N * 10 + 1 AS n
                        FROM 
                            (SELECT 0 AS N UNION SELECT 1 UNION SELECT 2 UNION SELECT 3 UNION SELECT 4 
                             UNION SELECT 5 UNION SELECT 6 UNION SELECT 7 UNION SELECT 8 UNION SELECT 9) a,
                            (SELECT 0 AS N UNION SELECT 1 UNION SELECT 2 UNION SELECT 3 UNION SELECT 4 
                             UNION SELECT 5 UNION SELECT 6 UNION SELECT 7 UNION SELECT 8 UNION SELECT 9) b
                        WHERE a.N + b.N * 10 + 1 <= @CurrentMonth
                    ) numbers
                ) m
                GROUP BY CONCAT(YEAR(month_date), '-Q', CEIL(MONTH(month_date) / 3))
            ),
            MemberRevenue AS (
                SELECT 
                    CONCAT(YEAR(o.order_date), '-Q', QUARTER(o.order_date)) AS period,
                    COALESCE(SUM(CASE WHEN o.order_type = 0 THEN o.total_order ELSE 0 END), 0) AS member,
                    COALESCE(SUM(CASE WHEN o.order_type IN (1, 2) THEN o.total_order ELSE 0 END), 0) AS lesson_packages
                FROM orders o
                WHERE o.order_date BETWEEN @StartDate AND @EndDate
                AND o.tenant_id = @TenantId
                GROUP BY CONCAT(YEAR(o.order_date), '-Q', QUARTER(o.order_date))
            ),
            CheckinRevenue AS (
                SELECT 
                    CONCAT(YEAR(cdc.date_time), '-Q', QUARTER(cdc.date_time)) AS period,
                    COALESCE(SUM(CASE WHEN cdc.price_for_caddie > 0 THEN cdc.price_for_caddie ELSE 0 END), 0) AS caddie,
                    COALESCE(SUM(CASE 
                        WHEN cdtp.order_type = 1
                        THEN (cdc.price* cdc.number_of_players) - cdc.m_discount - ((cdc.order_total * cdc.f_discount) / 100) 
                        ELSE 0 
                    END), 0) AS nine_hole,
                    COALESCE(SUM(CASE 
                        WHEN cdtp.order_type = 0 
                        THEN (cdc.price* cdc.number_of_players) - cdc.m_discount - ((cdc.order_total * cdc.f_discount) / 100) 
                        ELSE 0 
                    END), 0) AS trackman_range,
                    COALESCE(SUM(CASE
                        WHEN cdtp.order_type = 2
                        THEN (cdc.price* cdc.number_of_players) - cdc.m_discount - ((cdc.order_total * cdc.f_discount) / 100)
                        ELSE 0
                    END), 0) AS combo_nine_hole_and_tm,
                    COALESCE(SUM(CASE
                        WHEN cdtp.order_type IN (1, 2, 3)
                        THEN cdc.final_total
                        ELSE 0
                    END), 0) AS total_ticket_odd
                FROM card_daily_checkin cdc
                LEFT JOIN card_daily_tableprices cdtp ON cdtp.id = cdc.card_price_id
                WHERE cdc.date_time BETWEEN @StartDate AND @EndDate 
                AND (cdc.order_id IS NULL OR cdc.order_id = 0)
                AND cdc.tenant_id = @TenantId
                GROUP BY CONCAT(YEAR(cdc.date_time), '-Q', QUARTER(cdc.date_time))
            ),
            TransactionRevenue AS (
                SELECT 
                    CONCAT(YEAR(t.transaction_date), '-Q', QUARTER(t.transaction_date)) AS period,
                    COALESCE(SUM(CASE WHEN tb1.transaction_id IS NOT NULL THEN t.final_total ELSE 0 END), 0) AS event,
                    COALESCE(SUM(t.final_total), 0) AS total_transaction
                FROM transactions t
                LEFT JOIN (
                    SELECT transaction_id 
                    FROM transaction_sell_lines tsl 
                    INNER JOIN products p ON tsl.product_id = p.id
                    LEFT JOIN categories cate ON cate.id = p.category_id
                    WHERE p.tenant_id = @TenantId AND cate.name = 'Event'
                    GROUP BY tsl.transaction_id
                ) tb1 ON tb1.transaction_id = t.id
                WHERE t.sub_type = 'sell_order' 
                AND t.status = 'final'
                AND t.tenant_id = @TenantId
                AND t.transaction_date BETWEEN @StartDate AND @EndDate 
                GROUP BY CONCAT(YEAR(t.transaction_date), '-Q', QUARTER(t.transaction_date))
            )
            SELECT 
                tp.period AS month_and_quarter,
                COALESCE(m.member, 0) AS member,
                COALESCE(m.lesson_packages, 0) AS lesson_packages,
                COALESCE(c.nine_hole, 0) AS nine_hole,
                COALESCE(c.trackman_range, 0) AS trackman_range,
                COALESCE(c.combo_nine_hole_and_tm, 0) AS combo_nine_hole_and_tm,
                COALESCE(c.total_ticket_odd, 0) AS total_ticket_odd,
                COALESCE(c.caddie, 0) AS caddie,
                COALESCE(t.event, 0) AS event,
                COALESCE(t.total_transaction, 0) AS total_transaction,
                COALESCE(m.member + m.lesson_packages + c.nine_hole + c.trackman_range + c.combo_nine_hole_and_tm + t.event, 0) AS total_revenue,
                COALESCE((m.member + m.lesson_packages + c.nine_hole + c.trackman_range + c.combo_nine_hole_and_tm + t.event) - 
                         (m.member + m.lesson_packages + c.nine_hole + c.trackman_range + c.combo_nine_hole_and_tm + c.caddie + t.event), 0) AS other
            FROM TimePeriods tp
            LEFT JOIN MemberRevenue m ON tp.period = m.period
            LEFT JOIN CheckinRevenue c ON tp.period = c.period
            LEFT JOIN TransactionRevenue t ON tp.period = t.period
            ORDER BY tp.period";
            }

            result = (await _dbConnection.QueryAsync<ReportRevenueServiceResponse>(
                new CommandDefinition(
                    commandText: query,
                    parameters: new { Year = year, CurrentMonth = currentMonth, StartDate = startDate, EndDate = endDate, TenantId = tenantId },
                    cancellationToken: cancellationToken
                ))).AsList();

            foreach (var item in result)
            {
                var expectedTotalRevenue = (item.member ?? 0) + (item.lesson_packages ?? 0) +
                                          (item.total_ticket_odd ?? 0) + (item.@event ?? 0);
                item.total_revenue = expectedTotalRevenue;
                item.other = (item.total_revenue ?? 0) - (item.member ?? 0) - (item.lesson_packages ?? 0) -
                             (item.nine_hole ?? 0) - (item.trackman_range ?? 0) -
                             (item.combo_nine_hole_and_tm ?? 0) - (item.caddie ?? 0) - (item.@event ?? 0);
            }

            return new CustomReportResponse<List<ReportRevenueServiceResponse>>
            {
                status = 200,
                message = "Success",
                data = result
            };
        }
        #endregion

        #region export excel report revenue service
        public async Task<CustomReturnDataExcel<List<ReportRevenueServiceResponse>>> ExportReportRevenueServiceAsync(
        string topic,
        int year,
        int by_month_or_quarter,
        CancellationToken cancellationToken
        )
        {
            /* check tenant id */
            var TenantId = await _tenantProvider.GetTenantIdAsync(cancellationToken);
            var tenant_code = await _tenantProvider.ExcuteGetTenantCode(TenantId, cancellationToken);

            if (by_month_or_quarter != 1 && by_month_or_quarter != 2)
            {
                throw new BadRequestException("by_month_or_quarter must be either 1 or 2.");
            }

            if (year < 1900 || year > DateTime.Now.Year)
            {
                throw new BadRequestException("Invalid year provided.");
            }

            var currentMonth = DateTime.Now.Month;
            var currentQuarter = (currentMonth - 1) / 3 + 1;
            var startDate = new DateTime(year, 1, 1);
            var endDate = by_month_or_quarter == 1
                 ? new DateTime(year, currentMonth, DateTime.DaysInMonth(year, currentMonth))
                 : new DateTime(year, currentQuarter * 3, DateTime.DaysInMonth(year, currentQuarter * 3));

            var result = new List<ReportRevenueServiceResponse>();
            string query;

            if (by_month_or_quarter == 1)
            {
                query = @"
            WITH TimePeriods AS (
                SELECT DATE_FORMAT(month_date, '%Y-%m') AS period
                FROM (
                    SELECT DATE_FORMAT(@StartDate + INTERVAL (n - 1) MONTH, '%Y-%m-01') AS month_date
                    FROM (
                        SELECT a.N + b.N * 10 + 1 AS n
                        FROM 
                            (SELECT 0 AS N UNION SELECT 1 UNION SELECT 2 UNION SELECT 3 UNION SELECT 4 
                             UNION SELECT 5 UNION SELECT 6 UNION SELECT 7 UNION SELECT 8 UNION SELECT 9) a,
                            (SELECT 0 AS N UNION SELECT 1 UNION SELECT 2 UNION SELECT 3 UNION SELECT 4 
                             UNION SELECT 5 UNION SELECT 6 UNION SELECT 7 UNION SELECT 8 UNION SELECT 9) b
                        WHERE a.N + b.N * 10 + 1 <= @CurrentMonth
                    ) numbers
                ) m
                GROUP BY DATE_FORMAT(month_date, '%Y-%m')
            ),
            MemberRevenue AS (
                SELECT 
                    DATE_FORMAT(o.order_date, '%Y-%m') AS period,
                    COALESCE(SUM(CASE WHEN o.order_type = 0 THEN o.total_order ELSE 0 END), 0) AS member,
                    COALESCE(SUM(CASE WHEN o.order_type IN (1, 2) THEN o.total_order ELSE 0 END), 0) AS lesson_packages
                FROM orders o
                WHERE o.order_date BETWEEN @StartDate AND @EndDate
                AND o.tenant_id = @TenantId
                GROUP BY DATE_FORMAT(o.order_date, '%Y-%m')
            ),
            CheckinRevenue AS (
                SELECT 
                    DATE_FORMAT(cdc.date_time, '%Y-%m') AS period,
                    COALESCE(SUM(CASE WHEN cdc.price_for_caddie > 0 THEN cdc.price_for_caddie ELSE 0 END), 0) AS caddie,
                    COALESCE(SUM(CASE 
                        WHEN cdtp.order_type = 1
                        THEN (cdc.price * cdc.number_of_players) - cdc.m_discount - ((cdc.order_total * cdc.f_discount) / 100) 
                        ELSE 0 
                    END), 0) AS nine_hole,
                    COALESCE(SUM(CASE 
                        WHEN cdtp.order_type = 0 
                        THEN (cdc.price* cdc.number_of_players) - cdc.m_discount - ((cdc.order_total * cdc.f_discount) / 100) 
                        ELSE 0 
                    END), 0) AS trackman_range,
                    COALESCE(SUM(CASE
                        WHEN cdtp.order_type = 2
                        THEN (cdc.price* cdc.number_of_players) - cdc.m_discount - ((cdc.order_total * cdc.f_discount) / 100)
                        ELSE 0
                    END), 0) AS combo_nine_hole_and_tm,
                    COALESCE(SUM(CASE
                        WHEN cdtp.order_type IN (1, 2, 3)
                        THEN cdc.final_total
                        ELSE 0
                    END), 0) AS total_ticket_odd
                FROM card_daily_checkin cdc
                LEFT JOIN card_daily_tableprices cdtp ON cdtp.id = cdc.card_price_id
                WHERE cdc.date_time BETWEEN @StartDate AND @EndDate 
                AND (cdc.order_id IS NULL OR cdc.order_id = 0)
                AND cdc.tenant_id = @TenantId
                GROUP BY DATE_FORMAT(cdc.date_time, '%Y-%m')
            ),
            TransactionRevenue AS (
                SELECT 
                    DATE_FORMAT(t.transaction_date, '%Y-%m') AS period,
                    COALESCE(SUM(CASE WHEN tb1.transaction_id IS NOT NULL THEN t.final_total ELSE 0 END), 0) AS event,
                    COALESCE(SUM(t.final_total), 0) AS total_transaction
                FROM transactions t
                LEFT JOIN (
                    SELECT transaction_id 
                    FROM transaction_sell_lines tsl 
                    INNER JOIN products p ON tsl.product_id = p.id
                    LEFT JOIN categories cate ON cate.id = p.category_id
                    WHERE p.tenant_id = @TenantId AND cate.name = 'Event'
                    GROUP BY tsl.transaction_id
                ) tb1 ON tb1.transaction_id = t.id
                WHERE t.sub_type = 'sell_order' 
                AND t.status = 'final'
                AND t.tenant_id = @TenantId
                AND t.transaction_date BETWEEN @StartDate AND @EndDate 
                GROUP BY DATE_FORMAT(t.transaction_date, '%Y-%m')
            )
            SELECT 
                tp.period AS month_and_quarter,
                COALESCE(m.member, 0) AS member,
                COALESCE(m.lesson_packages, 0) AS lesson_packages,
                COALESCE(c.nine_hole, 0) AS nine_hole,
                COALESCE(c.trackman_range, 0) AS trackman_range,
                COALESCE(c.combo_nine_hole_and_tm, 0) AS combo_nine_hole_and_tm,
                COALESCE(c.total_ticket_odd, 0) AS total_ticket_odd,
                COALESCE(c.caddie, 0) AS caddie,
                COALESCE(t.event, 0) AS event,
                COALESCE(t.total_transaction, 0) AS total_transaction,
                COALESCE(m.member + m.lesson_packages + c.nine_hole + c.trackman_range + c.combo_nine_hole_and_tm + t.event, 0) AS total_revenue,
                COALESCE((m.member + m.lesson_packages + c.nine_hole + c.trackman_range + c.combo_nine_hole_and_tm + t.event) - 
                         (m.member + m.lesson_packages + c.nine_hole + c.trackman_range + c.combo_nine_hole_and_tm + c.caddie + t.event), 0) AS other
            FROM TimePeriods tp
            LEFT JOIN MemberRevenue m ON tp.period = m.period
            LEFT JOIN CheckinRevenue c ON tp.period = c.period
            LEFT JOIN TransactionRevenue t ON tp.period = t.period
            ORDER BY tp.period";
            }
            else
            {
                query = @"
            WITH TimePeriods AS (
                SELECT CONCAT(YEAR(month_date), '-Q', CEIL(MONTH(month_date) / 3)) AS period
                FROM (
                    SELECT DATE_FORMAT(@StartDate + INTERVAL (n - 1) MONTH, '%Y-%m-01') AS month_date
                    FROM (
                        SELECT a.N + b.N * 10 + 1 AS n
                        FROM 
                            (SELECT 0 AS N UNION SELECT 1 UNION SELECT 2 UNION SELECT 3 UNION SELECT 4 
                             UNION SELECT 5 UNION SELECT 6 UNION SELECT 7 UNION SELECT 8 UNION SELECT 9) a,
                            (SELECT 0 AS N UNION SELECT 1 UNION SELECT 2 UNION SELECT 3 UNION SELECT 4 
                             UNION SELECT 5 UNION SELECT 6 UNION SELECT 7 UNION SELECT 8 UNION SELECT 9) b
                        WHERE a.N + b.N * 10 + 1 <= @CurrentMonth
                    ) numbers
                ) m
                GROUP BY CONCAT(YEAR(month_date), '-Q', CEIL(MONTH(month_date) / 3))
            ),
            MemberRevenue AS (
                SELECT 
                    CONCAT(YEAR(o.order_date), '-Q', QUARTER(o.order_date)) AS period,
                    COALESCE(SUM(CASE WHEN o.order_type = 0 THEN o.total_order ELSE 0 END), 0) AS member,
                    COALESCE(SUM(CASE WHEN o.order_type IN (1, 2) THEN o.total_order ELSE 0 END), 0) AS lesson_packages
                FROM orders o
                WHERE o.order_date BETWEEN @StartDate AND @EndDate
                AND o.tenant_id = @TenantId
                GROUP BY CONCAT(YEAR(o.order_date), '-Q', QUARTER(o.order_date))
            ),
            CheckinRevenue AS (
                SELECT 
                    CONCAT(YEAR(cdc.date_time), '-Q', QUARTER(cdc.date_time)) AS period,
                    COALESCE(SUM(CASE WHEN cdc.price_for_caddie > 0 THEN cdc.price_for_caddie ELSE 0 END), 0) AS caddie,
                    COALESCE(SUM(CASE 
                        WHEN cdtp.order_type = 1
                        THEN (cdc.price * cdc.number_of_players) - cdc.m_discount - ((cdc.order_total * cdc.f_discount) / 100) 
                        ELSE 0 
                    END), 0) AS nine_hole,
                    COALESCE(SUM(CASE 
                        WHEN cdtp.order_type = 0 
                        THEN (cdc.price * cdc.number_of_players) - cdc.m_discount - ((cdc.order_total * cdc.f_discount) / 100) 
                        ELSE 0 
                    END), 0) AS trackman_range,
                    COALESCE(SUM(CASE
                        WHEN cdtp.order_type = 2
                        THEN (cdc.price * cdc.number_of_players) - cdc.m_discount - ((cdc.order_total * cdc.f_discount) / 100)
                        ELSE 0
                    END), 0) AS combo_nine_hole_and_tm,
                    COALESCE(SUM(CASE
                        WHEN cdtp.order_type IN (1, 2, 3)
                        THEN cdc.final_total
                        ELSE 0
                    END), 0) AS total_ticket_odd
                FROM card_daily_checkin cdc
                LEFT JOIN card_daily_tableprices cdtp ON cdtp.id = cdc.card_price_id
                WHERE cdc.date_time BETWEEN @StartDate AND @EndDate 
                AND (cdc.order_id IS NULL OR cdc.order_id = 0)
                AND cdc.tenant_id = @TenantId
                GROUP BY CONCAT(YEAR(cdc.date_time), '-Q', QUARTER(cdc.date_time))
            ),
            TransactionRevenue AS (
                SELECT 
                    CONCAT(YEAR(t.transaction_date), '-Q', QUARTER(t.transaction_date)) AS period,
                    COALESCE(SUM(CASE WHEN tb1.transaction_id IS NOT NULL THEN t.final_total ELSE 0 END), 0) AS event,
                    COALESCE(SUM(t.final_total), 0) AS total_transaction
                FROM transactions t
                LEFT JOIN (
                    SELECT transaction_id 
                    FROM transaction_sell_lines tsl 
                    INNER JOIN products p ON tsl.product_id = p.id
                    LEFT JOIN categories cate ON cate.id = p.category_id
                    WHERE p.tenant_id = @TenantId AND cate.name = 'Event'
                    GROUP BY tsl.transaction_id
                ) tb1 ON tb1.transaction_id = t.id
                WHERE t.sub_type = 'sell_order' 
                AND t.status = 'final'
                AND t.tenant_id = @TenantId
                AND t.transaction_date BETWEEN @StartDate AND @EndDate 
                GROUP BY CONCAT(YEAR(t.transaction_date), '-Q', QUARTER(t.transaction_date))
            )
            SELECT 
                tp.period AS month_and_quarter,
                COALESCE(m.member, 0) AS member,
                COALESCE(m.lesson_packages, 0) AS lesson_packages,
                COALESCE(c.nine_hole, 0) AS nine_hole,
                COALESCE(c.trackman_range, 0) AS trackman_range,
                COALESCE(c.combo_nine_hole_and_tm, 0) AS combo_nine_hole_and_tm,
                COALESCE(c.total_ticket_odd, 0) AS total_ticket_odd,
                COALESCE(c.caddie, 0) AS caddie,
                COALESCE(t.event, 0) AS event,
                COALESCE(t.total_transaction, 0) AS total_transaction,
                COALESCE(m.member + m.lesson_packages + c.nine_hole + c.trackman_range + c.combo_nine_hole_and_tm + t.event, 0) AS total_revenue,
                COALESCE((m.member + m.lesson_packages + c.nine_hole + c.trackman_range + c.combo_nine_hole_and_tm + t.event) - 
                         (m.member + m.lesson_packages + c.nine_hole + c.trackman_range + c.combo_nine_hole_and_tm + c.caddie + t.event), 0) AS other
            FROM TimePeriods tp
            LEFT JOIN MemberRevenue m ON tp.period = m.period
            LEFT JOIN CheckinRevenue c ON tp.period = c.period
            LEFT JOIN TransactionRevenue t ON tp.period = t.period
            ORDER BY tp.period";
            }

            result = (await _dbConnection.QueryAsync<ReportRevenueServiceResponse>(
                new CommandDefinition(
            commandText: query,
                    parameters: new { Year = year, CurrentMonth = currentMonth, StartDate = startDate, EndDate = endDate, TenantId = TenantId },
                    cancellationToken: cancellationToken
                ))).AsList();

            foreach (var item in result)
            {
                var expectedTotalRevenue = (item.member ?? 0) + (item.lesson_packages ?? 0) +
                                          (item.total_ticket_odd ?? 0) + (item.@event ?? 0);
                item.total_revenue = expectedTotalRevenue;
                item.other = (item.total_revenue ?? 0) - (item.member ?? 0) - (item.lesson_packages ?? 0) -
                             (item.nine_hole ?? 0) - (item.trackman_range ?? 0) -
                             (item.combo_nine_hole_and_tm ?? 0) - (item.caddie ?? 0) - (item.@event ?? 0);
            }

            var fileName = $"Report_revenue_service{DateTime.UtcNow.Ticks}.xlsx";
            var filePath = tenant_code + "/excel/exports/" + fileName;


            return new CustomReturnDataExcel<List<ReportRevenueServiceResponse>>
            {
                config = new Configs
                {
                    template_file = "BRD_BA_bao_cao_doanh_thu_dich_vu.xlsx",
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
                    report_name = "BÁO CÁO DOANH THU DỊCH VỤ",
                    start_date = startDate.ToString("yyyy-MM-dd"),
                    end_date = endDate.ToString("yyyy-MM-dd"),
                },
                data = result
            };
        }
        #endregion
    }
}
