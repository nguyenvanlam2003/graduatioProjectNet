using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Dapper;
using FlexCel.Report;
using GolfService.Application.Common.Dtos.Reports.TotalRevenues;
using GolfService.Application.Common.Dtos.Reports;
using GolfService.Application.Common.Interfaces.Reports;
using GolfService.Infrastructure.Helper.Common;
using GolfService.Share.SeeWork;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;

namespace GolfService.Infrastructure.Persistence.Repositories.Reports
{
    public class ReportTotalRevenueRepositories : IReportTotalRevenueRepositories
    {
        private readonly IDbConnection _dbConnection;
        private readonly ILogger<ReportTotalRevenueRepositories> _logger;
        private readonly IHttpContextAccessor _httpContextAccessor;
        public ReportTotalRevenueRepositories(IHttpContextAccessor httpContext, IDbConnection dbConnection, ILogger<ReportTotalRevenueRepositories> logger)
        {
            _dbConnection = dbConnection;
            _logger = logger;
            _httpContextAccessor = httpContext;
        }

        public async Task<UploadExcelMessage> ExportTotalRevenueReportAsync(TotalRevenueFilterDto totalRevenueFilterDto, string topic)
        {
            MetaRespones metaResponse = new MetaRespones();
            try
            {
                string whereOrder = "";
                string whereBooking = "";
                var parameters = new DynamicParameters();
                parameters.Add("@tenant_id", totalRevenueFilterDto.tenant_id);

                // doanh thu vé lẻ
                StringBuilder cteSingleTicket = new StringBuilder(@"with payment_methods as (
                                                                select 
                                                                    refer_id,
                                                                    group_concat(
                                                                    DISTINCT
                                                                    case 
                                                                        when payment_type_id = 1355 then 'cash'
                                                                        when payment_type_id = 1356 then 'bank_transfer'
                                                                        when payment_type_id = 8018 then 'pos'
                                                                        when payment_type_id = 9473 then 'card'
                                                                        when payment_type_id = 30492 then 'point'
                                                                        when payment_type_id = 31586 then 'wallet'
                                                                        when payment_type_id = 33278 then 'card2'
                                                                        when payment_type_id = 41877 then 'viettin'
                                                                        else 'other'
                                                                    end
                                                                    ) as payment_methods
                                                                from gym_incomes
                                                                where refer_type = 'booking_pitch' and tenant_id = @tenant_id
                                                                group by refer_id
                                                            ),discounts as(
                                                                select bp.id , bp.code, bp.booking_type , bp.parent_id , bp.is_event , 
                                                            COALESCE(case 
 	                                                            when bp.is_event =1 then (select sum(distinct bp2.max_hour) from booking_pitches bp2 where bp2.parent_id  = bp.parent_id   and bp2.line_id is not null  and bp2.tenant_id = @tenant_id )
 	                                                            else (select sum(bp2.max_hour) from booking_pitches bp2 where bp2.parent_id  = bp.id  and bp2.parent_id is not null   and bp2.tenant_id = @tenant_id )
                                                                end,0) as max_hour,
                                                                bp.discount , bp.discount_type,
                                                                case 
 	                                                            when bp.is_event =1 then bp.unit_price 
 	                                                            else bp.total_amount 
                                                                end as total_amount,
                                                            COALESCE(case 
 	                                                            when bp.is_event =1 then 
 	                                                            (
 		                                                            case 
  			                                                            when bp.discount_type ='fixed' then bp.discount 
  			                                                            else bp.discount * bp.unit_price  /100
		                                                            end
	                                                            )
	                                                            else
	                                                            (
		                                                            case 
  			                                                            when bp.discount_type ='fixed' then bp.discount 
  			                                                            else bp.discount * bp.total_amount /100
		                                                            end
	                                                            )
                                                                end,0)
                                                                as discount_amount , COALESCE(bp.tax_amount,0) as tax_amount
                                                                from booking_pitches bp 
                                                            where (bp.parent_id is null and bp.is_event =0)  or (bp.is_event =1 and bp.member_id is not null) and bp.tenant_id = @tenant_id
                                                            ),single_ticket_revenues as(
                                                            select bp.id , bp.code,bp.member_id , m.full_name  ,d.total_amount , d.discount_amount, d.max_hour  as quantity,   
                                                            d.total_amount -d.discount_amount  as total_amount_before_vat, d.tax_amount as VAT, bp.final_total_amount  ,
                                                            COALESCE(pm.payment_methods,'unpaid') as payment_method, b.name as branch_name
                                                            from booking_pitches bp
                                                            join discounts d on d.id = bp.id
                                                            left join members m on m.id = bp.member_id  
                                                            left join payment_methods pm on pm.refer_id = bp.id
                                                            left join branches b on b.id = bp.branch_id 
                                                            where bp.tenant_id = @tenant_id and bp.order_id is null and bp.is_month =0 ");
                string selectSingleTicketRevenue = " )select * from single_ticket_revenues ";
                string sumSingleTicketRevenue = " )select sum(quantity) as sum_quantity , sum(final_total_amount) as sum_final_amount from single_ticket_revenues";
                // doanh thu nước
                StringBuilder cteService = new StringBuilder(@"WITH payment_methods AS (
                                                            SELECT 
                                                                transaction_id,
                                                                GROUP_CONCAT(DISTINCT method) AS payment_methods
                                                            FROM transaction_payments
                                                            WHERE tenant_id = @tenant_id
                                                            GROUP BY transaction_id
                                                        ),
                                                        services AS (
                                                            SELECT 
                                                                m.id AS member_id, 
                                                                m.full_name,
                                                                t.id, 
                                                                t.invoice_no AS code, 
                                                                tsl.product_id, 
                                                                p.name AS product_name,
                                                                tsl.unit_price * tsl.quantity AS total_amount, 
                                                                tsl.quantity, 
                                                                CASE 
                                                                    WHEN tsl.line_discount_type = 'fixed' THEN tsl.line_discount_amount 
                                                                    ELSE tsl.unit_price * tsl.quantity * tsl.line_discount_amount / 100 
                                                                END AS discount_amount, 
                                                                tsl.item_tax,
                                                                COALESCE(pm.payment_methods, 'unpaid') AS payment_methods, 
                                                                t.transaction_date , t.branch_id, b.name as branch_name
                                                            FROM transactions t
                                                            JOIN transaction_sell_lines tsl ON t.id = tsl.transaction_id
                                                            JOIN customers c ON c.id = t.customer_id
                                                            JOIN products p ON p.id = tsl.product_id
                                                            JOIN members m ON m.id = c.subject_id 
                                                                           AND c.subject_type = 'App\\Models\\Member\\Member'
                                                            LEFT JOIN payment_methods pm ON pm.transaction_id = t.id
                                                            left JOIN branches b on b.id = t.branch_id
                                                            WHERE 
                                                                t.tenant_id = @tenant_id
                                                        ), water_sale_revenues as (
                                                        SELECT 
                                                            pm.member_id,
                                                            pm.full_name,
                                                            pm.id,
                                                            pm.code,
                                                            pm.product_id,
                                                            pm.product_name,
                                                            pm.total_amount,
                                                            pm.discount_amount,
                                                            pm.total_amount - pm.discount_amount AS total_amount_before_vat,
                                                            pm.item_tax as VAT,pm.quantity ,
                                                            pm.total_amount - pm.discount_amount + pm.item_tax AS final_total_amount,
                                                            pm.payment_methods as payment_method, pm.transaction_date,
                                                            pm.branch_name
                                                        FROM services pm where 1=1 ");
                string selectService = " )select * from water_sale_revenues";
                string sumService = " )select sum(quantity) as sum_quantity , sum(final_total_amount) as sum_final_amount from water_sale_revenues";

                if (totalRevenueFilterDto.payment_methods != null && totalRevenueFilterDto.payment_methods.Any())
                {
                    var conditions = totalRevenueFilterDto.payment_methods
                                     .Select(pm => $"find_in_set('{pm}', pm.payment_methods)").ToList();

                    string whereClause = $" and ({string.Join(" or ", conditions)})";
                    whereBooking += whereClause;
                    whereOrder += whereClause;
                    cteSingleTicket.Append(whereClause);
                    cteService.Append(whereClause);
                }

                if (!string.IsNullOrEmpty(totalRevenueFilterDto.fromDate) && !string.IsNullOrEmpty(totalRevenueFilterDto.toDate) && totalRevenueFilterDto.fromDate != "string" && totalRevenueFilterDto.toDate != "string")
                {
                    whereOrder += " and (o.order_date >=@from_date and o.order_date <=@to_date)";
                    whereBooking += " and (bp.created_at >=@from_date and bp.created_at <=@to_date)";
                    cteSingleTicket.Append(" and (bp.created_at >=@from_date and bp.created_at <=@to_date) ");
                    cteService.Append(" and (pm.transaction_date  >=@from_date and pm.transaction_date <= @to_date )");
                    parameters.Add("@from_date", $"{totalRevenueFilterDto.fromDate} 00:00:00");
                    parameters.Add("@to_date", $"{totalRevenueFilterDto.toDate} 23:59:59");
                }
                else
                {
                    // 🗓 Lấy đầu và cuối tháng hiện tại
                    var now = DateTime.Now;
                    var startOfMonth = new DateTime(now.Year, now.Month, 1);
                    var endOfMonth = startOfMonth.AddMonths(1).AddDays(-1);
                    totalRevenueFilterDto.fromDate = startOfMonth.ToString("yyyy-MM-dd");
                    totalRevenueFilterDto.toDate = endOfMonth.ToString("yyyy-MM-dd");

                    whereOrder += " and (o.order_date >=@from_date and o.order_date <=@to_date)";
                    whereBooking += " and (bp.created_at >=@from_date and bp.created_at <=@to_date)";
                    cteSingleTicket.Append(" and (bp.created_at >=@from_date and bp.created_at <=@to_date) ");
                    cteService.Append(" and (pm.transaction_date  >=@from_date and pm.transaction_date <= @to_date )");
                    parameters.Add("@from_date", $"{totalRevenueFilterDto.fromDate} 00:00:00");
                    parameters.Add("@to_date", $"{totalRevenueFilterDto.toDate} 23:59:59");
                }

                if (totalRevenueFilterDto.branch_ids != null && totalRevenueFilterDto.branch_ids.Any())
                {
                    whereOrder += " and o.branch_id in @branch_ids ";
                    whereBooking += " and bp.branch_id in @branch_ids ";
                    cteSingleTicket.Append(" and bp.branch_id in @branch_ids");
                    cteService.Append("  and pm.branch_id in @branch_ids ");
                    parameters.Add("@branch_ids", totalRevenueFilterDto.branch_ids);
                }

                // lấy doanh thu báo cáo cố định
                StringBuilder cteFixedRevune = new StringBuilder(@$"with payment_methods as (
                                                                  select 
                                                                      refer_id,
                                                                      group_concat(
                                                                        DISTINCT
                                                                        case 
                                                                          when payment_type_id = 1355 or payment_type ='cash' then 'cash'
                                                                          when payment_type_id = 1356 or payment_type ='bank_transfer' then 'bank_transfer'
                                                                          when payment_type_id = 8018 or payment_type ='pos' then 'pos'
                                                                          when payment_type_id = 9473 or payment_type ='card' then 'card'
                                                                          when payment_type_id = 30492 or payment_type ='point' then 'point'
                                                                          when payment_type_id = 31586 or payment_type ='wallet' then 'wallet'
                                                                          when payment_type_id = 33278 or payment_type ='card2' then 'card2'
                                                                          when payment_type_id = 41877 or payment_type ='viettin' then 'viettin'
                                                                          else 'other'
                                                                        end
                                                                      ) as payment_methods
                                                                  from gym_incomes
                                                                  where (refer_type = 'GYM_ORDER' or refer_type ='booking_pitch') and tenant_id = @tenant_id 
                                                                  group by refer_id
                                                                ),discounts as(
                                                                select bp.id , bp.code, bp.booking_type , bp.parent_id , bp.is_event , 
                                                            COALESCE(case 
 	                                                            when bp.is_event =1 then (select sum(distinct bp2.max_hour) from booking_pitches bp2 where bp2.parent_id  = bp.parent_id   and bp2.line_id is not null  and bp2.tenant_id = @tenant_id )
 	                                                            else (select sum(bp2.max_hour) from booking_pitches bp2 where bp2.parent_id  = bp.id  and bp2.parent_id is not null   and bp2.tenant_id = @tenant_id )
                                                                end,0) as max_hour,
                                                                bp.discount , bp.discount_type,
                                                                case 
 	                                                            when bp.is_event =1 then bp.unit_price 
 	                                                            else bp.total_amount 
                                                                end as total_amount,
                                                            COALESCE(case 
 	                                                            when bp.is_event =1 then 
 	                                                            (
 		                                                            case 
  			                                                            when bp.discount_type ='fixed' then bp.discount 
  			                                                            else bp.discount * bp.unit_price  /100
		                                                            end
	                                                            )
	                                                            else
	                                                            (
		                                                            case 
  			                                                            when bp.discount_type ='fixed' then bp.discount 
  			                                                            else bp.discount * bp.total_amount /100
		                                                            end
	                                                            )
                                                                end,0)
                                                                as discount_amount , COALESCE(bp.tax_amount,0) as tax_amount
                                                                from booking_pitches bp 
                                                                 where (bp.parent_id is null and bp.is_event =0)  or (bp.is_event =1 and bp.member_id is not null) and bp.tenant_id = @tenant_id
                                                            ),fixed_revenues as (
                                                                  select 
                                                                      o.id,
                                                                      o.order_code as code , 
                                                                      o.member_id, 
                                                                      m.full_name,
                                                                      o.total_order_discount as total_amount,
                                                                      ((o.total_order_discount * o.f_discount) / 100) + o.m_discount as discount_amount, 
                                                                      o.total_order_discount - (((o.total_order_discount * o.f_discount) / 100) + o.m_discount) as total_amount_before_vat,
                                                                      o.m_vat as VAT, 
                                                                      o.total_order as final_total_amount,
                                                                      t.num_rehearsal as quantity,
                                                                      COALESCE(pm.payment_methods,'unpaid') as payment_method,
                                                                      b.name as branch_name
                                                                  from orders o 
                                                                  join tableprices t on o.table_price_id = t.id and t.is_hour_rehearsal = 1
                                                                  left join members m on m.id = o.member_id 
                                                                  left join payment_methods pm on pm.refer_id = o.id
                                                                  left join branches b on b.id = o.branch_id 
                                                                  where o.tenant_id = @tenant_id {whereOrder}
                                                                  union 
                                                                  select 
                                                                  	   bp.id ,
                                                                  	   bp.code ,
                                                                  	   bp.member_id ,
                                                                  	   m.full_name  ,
                                                                  	   d.total_amount ,
                                                                  	   d.discount_amount ,
																	   d.total_amount -d.discount_amount  as total_amount_before_vat, 
																	   d.tax_amount as VAT,
																	   bp.final_total_amount ,
																	   d.max_hour  as quantity,
																	   COALESCE(pm.payment_methods,'unpaid') as payment_method,
                                                                       b.name as branch_name
																 from booking_pitches bp
																 join discounts d on d.id = bp.id
																 left join members m on m.id = bp.member_id  
    															 left join payment_methods pm on pm.refer_id = bp.id
                                                                 left join branches b on b.id = bp.branch_id 
																 where bp.tenant_id = @tenant_id and bp.order_id is null and bp.is_month =1 {whereBooking}  ");
                string selectFixedRevenue = " )select * from fixed_revenues ";
                string sumFixedRevenue = " )select sum(quantity) as sum_quantity , sum(final_total_amount) as sum_final_amount from fixed_revenues";
                List<TotalRevenueBookingResDto> fixedRevenueRaw;
                List<TotalRevenueBookingResDto> singleTicketRaw;
                List<TotalRevenueServiceResDto> serviceRaw;
                TotalRevenueSummaryResDto summaryFixedRaw;
                TotalRevenueSummaryResDto summarySingleTicketRaw;
                TotalRevenueSummaryResDto summaryServiceRaw;
                string sql = cteFixedRevune + selectFixedRevenue + ";" + cteFixedRevune + sumFixedRevenue
                            + ";" + cteSingleTicket + selectSingleTicketRevenue + ";" + cteSingleTicket + sumSingleTicketRevenue
                            + ";" + cteService + selectService + ";" + cteService + sumService;
                using (var multi = await _dbConnection.QueryMultipleAsync(sql, parameters))
                {
                    fixedRevenueRaw = (await multi.ReadAsync<TotalRevenueBookingResDto>()).ToList();
                    summaryFixedRaw = await multi.ReadFirstOrDefaultAsync<TotalRevenueSummaryResDto>();
                    singleTicketRaw = (await multi.ReadAsync<TotalRevenueBookingResDto>()).ToList();
                    summarySingleTicketRaw = await multi.ReadFirstOrDefaultAsync<TotalRevenueSummaryResDto>();
                    serviceRaw = (await multi.ReadAsync<TotalRevenueServiceResDto>()).ToList();
                    summaryServiceRaw = await multi.ReadFirstOrDefaultAsync<TotalRevenueSummaryResDto>();
                }
                var fixedRevenueRawIndex = fixedRevenueRaw.Select((item, index) =>
                {
                    item.stt = index + 1; // đánh số từ 1
                    return item;
                }).ToList();
                var singleTicketRawIndex = singleTicketRaw.Select((item, index) =>
                {
                    item.stt = index + 1; // đánh số từ 1
                    return item;
                }).ToList();
                var serviceRawIndex = serviceRaw
        .GroupBy(x => new { x.id, x.code, x.member_id })
        .SelectMany((group, groupIndex) =>
        {
            int stt = groupIndex + 1;

            // Duyệt qua từng phần tử trong nhóm
            return group.Select((item, itemIndex) =>
            {
                if (itemIndex == 0)
                {
                    // Bản ghi đầu tiên trong nhóm
                    item.stt = stt;
                }
                else
                {
                    // Các bản ghi sau: để trống
                    item.stt = null;
                    item.code = "";
                    item.full_name = "";
                }

                return item;
            });
        })
        .ToList();

                //var serviceRawIndex = serviceRaw
                //                    .GroupBy(x => new { x.id, x.code, x.member_id })
                //                    .SelectMany((group, groupIndex) =>
                //                    {
                //                        int sttDon = (int)groupIndex + 1; // số thứ tự đơn hàng
                //                        var items = group.ToList();

                //                        // Nếu đơn chỉ có 1 sản phẩm
                //                        if (items.Count == 1)
                //                        {
                //                            items[0].stt = $"{sttDon}";
                //                        }
                //                        else
                //                        {
                //                            for (int i = 0; i < items.Count; i++)
                //                            {
                //                                items[i].stt = $"{sttDon}.{i + 1}";
                //                            }
                //                        }
                //                        return items;
                //                    })
                //                    .ToList();

                var groupedServices = serviceRawIndex
                                    .GroupBy(item => new { item.id, item.code, item.member_id })
                                    .Select(g => new
                                    {
                                        id = g.Key.id,
                                        code = g.Key.code,
                                        member_id = g.Key.member_id,
                                        full_name = g.First().full_name
                                    })
                                    .ToList();

                string tenant_code = await _dbConnection.QueryFirstOrDefaultAsync<string>("SELECT tenant_code FROM tenants WHERE id = @tenant_id", new { tenant_id = totalRevenueFilterDto.tenant_id });
                var fileName = $"TotalRevenue-{DateTime.UtcNow.Ticks}.xlsx";
                //var filePath = tenant_code + "/excel/exports/" + fileName;

                var sumTotalAmountFinal = summaryFixedRaw.sum_final_amount + summaryServiceRaw.sum_final_amount + summarySingleTicketRaw.sum_final_amount;
                //var result = new ExportExcellMessage
                //{
                //    config = new
                //    {
                //        template_file = "BA_Bao_cao_doanh_thu_tong_hop.xlsx",
                //        file_name = fileName,
                //        topic = topic,
                //        tenant_code = tenant_code,
                //        template_level = 2.0,
                //        file_path = filePath,
                //        dir_template = "\\/var\\/www\\/nextcrm-worker\\/storage\\/app\\/public\\/excel_templates",
                //        dir_tmp = "\\/var\\/www\\/nextcrm-worker\\/storage\\/app\\/public\\/excel_tmp",
                //    },
                //    global_marker = new
                //    {
                //        startDate = totalRevenueFilterDto.fromDate,
                //        endDate = totalRevenueFilterDto.toDate,
                //        fixedSumQuantity = summaryFixedRaw.sum_quantity,
                //        fixedSumFinalAmount = summaryFixedRaw.sum_final_amount,
                //        singleTicketSumQuantity = summarySingleTicketRaw.sum_quantity,
                //        singleTicketumFinalAmount = summarySingleTicketRaw.sum_final_amount,
                //        serviceSumQuantity = summaryServiceRaw.sum_quantity,
                //        serviceSumFinalAmount = summaryServiceRaw.sum_final_amount,
                //    },
                //    data = new
                //    {
                //        categories = new List<dynamic>
                //        {
                //            new { id = 1, name = "Doanh thu cố định" },
                //            new { id = 2, name = "Doanh thu vé lẻ" },
                //        },
                //        fixed_revenues = fixedRevenueRawIndex,
                //        single_ticket_revenues = singleTicketRawIndex,
                //        grouped_services = groupedServices,
                //        service_revenues = serviceRawIndex,
                //    },
                //};


                // xuất excel theo Flexcel 

                DataSet data = new DataSet();
                // chuyển về data table 
                var json_fixed_revenues = JsonConvert.SerializeObject(fixedRevenueRawIndex);
                DataTable table_fixed_revenues = JsonConvert.DeserializeObject<DataTable>(json_fixed_revenues);
                table_fixed_revenues.TableName = "fixed_revenues";
                var json_single_ticket_revenues = JsonConvert.SerializeObject(singleTicketRawIndex);
                DataTable table_single_ticket_revenues = JsonConvert.DeserializeObject<DataTable>(json_single_ticket_revenues);
                table_single_ticket_revenues.TableName = "single_ticket_revenues";

                //var json_grouped_services = JsonConvert.SerializeObject(groupedServices);
                //DataTable table_grouped_services = JsonConvert.DeserializeObject<DataTable>(json_grouped_services);
                //table_grouped_services.TableName = "grouped_services";
                var json_service_revenues = JsonConvert.SerializeObject(serviceRawIndex);
                DataTable table_service_revenues = JsonConvert.DeserializeObject<DataTable>(json_service_revenues);
                table_service_revenues.TableName = "service_revenues";


                //data.Tables.Add(table_categories);
                data.Tables.Add(table_fixed_revenues);
                data.Tables.Add(table_single_ticket_revenues);
                data.Tables.Add(table_service_revenues);
                //data.Tables.Add(table_grouped_services);

                var basePath = Directory.GetCurrentDirectory();
                //var privateKeyPath = Path.Combine(basePath, "Keys", "private_key.txt");
                var TemplatePathLocal = Path.Combine(basePath, "Templates", "BA_Bao_cao_doanh_thu_tong_hop.xlsx");
                var ReportPathLocal = Path.Combine(basePath, "Reports", fileName);



                using (FlexCelReport fr = new FlexCelReport(true))
                {
                    fr.SetValue("startDate", totalRevenueFilterDto.fromDate);
                    fr.SetValue("endDate", totalRevenueFilterDto.toDate);
                    fr.SetValue("fixedSumQuantity", summaryFixedRaw.sum_quantity);
                    fr.SetValue("singleTicketSumQuantity", summarySingleTicketRaw.sum_quantity);
                    fr.SetValue("serviceSumQuantity", summaryServiceRaw.sum_quantity);
                    fr.SetValue("fixedSumFinalAmount", summaryFixedRaw.sum_final_amount);
                    fr.SetValue("singleTicketumFinalAmount", summarySingleTicketRaw.sum_final_amount);
                    fr.SetValue("serviceSumFinalAmount", summaryServiceRaw.sum_final_amount);
                    fr.SetValue("sumTotalAmountFinal", sumTotalAmountFinal);
                    fr.AddTable(data);
                    fr.Run(TemplatePathLocal, ReportPathLocal);
                }
                metaResponse.message = $"Đã xuất file thành công tại thư mục{ReportPathLocal}";
                _logger.LogInformation(message: metaResponse.message);

                var excelBytes = await File.ReadAllBytesAsync(ReportPathLocal);
                var base64Excel = Convert.ToBase64String(excelBytes);
                UploadExcelMessage uploadExcelMessage = new UploadExcelMessage
                {
                    Base64Content = base64Excel,
                    FileName = fileName,
                    Topic = topic,
                };
                return uploadExcelMessage;
                //return System.Text.Json.JsonSerializer.Serialize(result);
            }
            catch (Exception ex)
            {
                _logger.LogError($"Lỗi catch: {ex}| StackTrace: {ex.StackTrace}");
                return null;
            }
            throw new NotImplementedException();
        }

        public async Task<string> GetTotalRevenueReportAsync(TotalRevenueFilterDto totalRevenueFilterDto)
        {
            MetaRespones metaResponse = new MetaRespones();
            try
            {
                // Lấy giá trị header
                var header = GetValueHeader.GetData(_httpContextAccessor.HttpContext.Request);
                // Kiểm tra xem header có null hay không
                if (string.IsNullOrEmpty(header.TenantId))
                {
                    bool isLocalhost = _httpContextAccessor.HttpContext.Request.Host.Host.Contains("localhost");
                    if (!isLocalhost)
                    {
                        metaResponse.status_code = 1;
                        metaResponse.message = (string.IsNullOrEmpty(header.TenantId) ? "tenant_Id is required." : string.Empty);

                        return System.Text.Json.JsonSerializer.Serialize(new
                        {

                            meta = metaResponse,
                            data = new List<object>()
                        });
                    }
                }
                else
                {
                    totalRevenueFilterDto.tenant_id = string.IsNullOrEmpty(header.TenantId) != true ? uint.Parse(header.TenantId) : null;
                }

                string whereOrder = "";
                string whereBooking = "";
                var parameters = new DynamicParameters();
                parameters.Add("@tenant_id", totalRevenueFilterDto.tenant_id);


                // doanh thu vé lẻ
                StringBuilder cteSingleTicket = new StringBuilder(@"with payment_methods as (
                                                                select 
                                                                    refer_id,
                                                                    group_concat(
                                                                    DISTINCT
                                                                    case 
                                                                        when payment_type_id = 1355 then 'cash'
                                                                        when payment_type_id = 1356 then 'bank_transfer'
                                                                        when payment_type_id = 8018 then 'pos'
                                                                        when payment_type_id = 9473 then 'card'
                                                                        when payment_type_id = 30492 then 'point'
                                                                        when payment_type_id = 31586 then 'wallet'
                                                                        when payment_type_id = 33278 then 'card2'
                                                                        when payment_type_id = 41877 then 'viettin'
                                                                        else 'other'
                                                                    end
                                                                    ) as payment_methods
                                                                from gym_incomes
                                                                where refer_type = 'booking_pitch' and tenant_id = @tenant_id
                                                                group by refer_id
                                                            ),discounts as(
                                                                select bp.id , bp.code, bp.booking_type , bp.parent_id , bp.is_event , 
                                                            COALESCE(case 
 	                                                            when bp.is_event =1 then (select sum(distinct bp2.max_hour) from booking_pitches bp2 where bp2.parent_id  = bp.parent_id   and bp2.line_id is not null  and bp2.tenant_id = @tenant_id )
 	                                                            else (select sum(bp2.max_hour) from booking_pitches bp2 where bp2.parent_id  = bp.id  and bp2.parent_id is not null   and bp2.tenant_id = @tenant_id )
                                                                end,0) as max_hour,
                                                                bp.discount , bp.discount_type,
                                                                case 
 	                                                            when bp.is_event =1 then bp.unit_price 
 	                                                            else bp.total_amount 
                                                                end as total_amount,
                                                            COALESCE(case 
 	                                                            when bp.is_event =1 then 
 	                                                            (
 		                                                            case 
  			                                                            when bp.discount_type ='fixed' then bp.discount 
  			                                                            else bp.discount * bp.unit_price  /100
		                                                            end
	                                                            )
	                                                            else
	                                                            (
		                                                            case 
  			                                                            when bp.discount_type ='fixed' then bp.discount 
  			                                                            else bp.discount * bp.total_amount /100
		                                                            end
	                                                            )
                                                                end,0)
                                                                as discount_amount , COALESCE(bp.tax_amount,0) as tax_amount
                                                                from booking_pitches bp 
                                                            where (bp.parent_id is null and bp.is_event =0)  or (bp.is_event =1 and bp.member_id is not null) and bp.tenant_id = @tenant_id
                                                            ),single_ticket_revenues as(
                                                            select bp.id , bp.code,bp.member_id , m.full_name  ,d.total_amount , d.discount_amount, d.max_hour  as quantity,   
                                                            d.total_amount -d.discount_amount  as total_amount_before_vat, d.tax_amount as VAT, bp.final_total_amount  ,
                                                            COALESCE(pm.payment_methods,'unpaid') as payment_method, b.name as branch_name
                                                            from booking_pitches bp
                                                            join discounts d on d.id = bp.id
                                                            left join members m on m.id = bp.member_id  
                                                            left join payment_methods pm on pm.refer_id = bp.id
                                                            left join branches b on b.id = bp.branch_id 
                                                            where bp.tenant_id = @tenant_id and bp.order_id is null and bp.is_month =0 ");
                string selectSingleTicketRevenue = " )select * from single_ticket_revenues ";
                string sumSingleTicketRevenue = " )select sum(quantity) as sum_quantity , sum(final_total_amount) as sum_final_amount from single_ticket_revenues";
                // doanh thu nước
                StringBuilder cteService = new StringBuilder(@"WITH payment_methods AS (
                                                            SELECT 
                                                                transaction_id,
                                                                GROUP_CONCAT(DISTINCT method) AS payment_methods
                                                            FROM transaction_payments
                                                            WHERE tenant_id = @tenant_id
                                                            GROUP BY transaction_id
                                                        ),
                                                        services AS (
                                                            SELECT 
                                                                m.id AS member_id, 
                                                                m.full_name,
                                                                t.id, 
                                                                t.invoice_no AS code, 
                                                                tsl.product_id, 
                                                                p.name AS product_name,
                                                                tsl.unit_price * tsl.quantity AS total_amount, 
                                                                tsl.quantity, 
                                                                CASE 
                                                                    WHEN tsl.line_discount_type = 'fixed' THEN tsl.line_discount_amount 
                                                                    ELSE tsl.unit_price * tsl.quantity * tsl.line_discount_amount / 100 
                                                                END AS discount_amount, 
                                                                tsl.item_tax,
                                                                COALESCE(pm.payment_methods, 'unpaid') AS payment_methods, 
                                                                t.transaction_date , t.branch_id, b.name as branch_name
                                                            FROM transactions t
                                                            JOIN transaction_sell_lines tsl ON t.id = tsl.transaction_id
                                                            JOIN customers c ON c.id = t.customer_id
                                                            JOIN products p ON p.id = tsl.product_id
                                                            JOIN members m ON m.id = c.subject_id 
                                                                           AND c.subject_type = 'App\\Models\\Member\\Member'
                                                            LEFT JOIN payment_methods pm ON pm.transaction_id = t.id
                                                            left JOIN branches b on b.id = t.branch_id
                                                            WHERE 
                                                                t.tenant_id = @tenant_id
                                                        ), water_sale_revenues as (
                                                        SELECT 
                                                            pm.member_id,
                                                            pm.full_name,
                                                            pm.id,
                                                            pm.code,
                                                            pm.product_id,
                                                            pm.product_name,
                                                            pm.total_amount,
                                                            pm.discount_amount,
                                                            pm.total_amount - pm.discount_amount AS total_amount_before_vat,
                                                            pm.item_tax as VAT,pm.quantity ,
                                                            pm.total_amount - pm.discount_amount + pm.item_tax AS final_total_amount,
                                                            pm.payment_methods as payment_method, pm.transaction_date,
                                                            pm.branch_name
                                                        FROM services pm where 1=1 ");
                string selectService = " )select * from water_sale_revenues";
                string sumService = " )select sum(quantity) as sum_quantity , sum(final_total_amount) as sum_final_amount from water_sale_revenues";

                if (totalRevenueFilterDto.payment_methods != null && totalRevenueFilterDto.payment_methods.Any())
                {
                    var conditions = totalRevenueFilterDto.payment_methods
                                     .Select(pm => $"find_in_set('{pm}', pm.payment_methods)").ToList();

                    string whereClause = $" and ({string.Join(" or ", conditions)})";
                    whereBooking += whereClause;
                    whereOrder += whereClause;
                    cteSingleTicket.Append(whereClause);
                    cteService.Append(whereClause);
                }

                if (!string.IsNullOrEmpty(totalRevenueFilterDto.fromDate) && !string.IsNullOrEmpty(totalRevenueFilterDto.toDate) && totalRevenueFilterDto.fromDate != "string" && totalRevenueFilterDto.toDate != "string")
                {
                    whereOrder += " and (o.order_date >=@from_date and o.order_date <=@to_date)";
                    whereBooking += " and (bp.created_at >=@from_date and bp.created_at <=@to_date)";
                    cteSingleTicket.Append(" and (bp.created_at >=@from_date and bp.created_at <=@to_date) ");
                    cteService.Append(" and (pm.transaction_date  >=@from_date and pm.transaction_date <= @to_date )");
                    parameters.Add("@from_date", $"{totalRevenueFilterDto.fromDate} 00:00:00");
                    parameters.Add("@to_date", $"{totalRevenueFilterDto.toDate} 23:59:59");
                }
                else
                {
                    // 🗓 Lấy đầu và cuối tháng hiện tại
                    var now = DateTime.Now;
                    var startOfMonth = new DateTime(now.Year, now.Month, 1);
                    var endOfMonth = startOfMonth.AddMonths(1).AddDays(-1);
                    totalRevenueFilterDto.fromDate = startOfMonth.ToString("yyyy-MM-dd");
                    totalRevenueFilterDto.toDate = endOfMonth.ToString("yyyy-MM-dd");

                    whereOrder += " and (o.order_date >=@from_date and o.order_date <=@to_date)";
                    whereBooking += " and (bp.created_at >=@from_date and bp.created_at <=@to_date)";
                    cteSingleTicket.Append(" and (bp.created_at >=@from_date and bp.created_at <=@to_date) ");
                    cteService.Append(" and (pm.transaction_date  >=@from_date and pm.transaction_date <= @to_date )");
                    parameters.Add("@from_date", $"{totalRevenueFilterDto.fromDate} 00:00:00");
                    parameters.Add("@to_date", $"{totalRevenueFilterDto.toDate} 23:59:59");
                }

                if (totalRevenueFilterDto.branch_ids != null && totalRevenueFilterDto.branch_ids.Any())
                {
                    whereOrder += " and o.branch_id in @branch_ids ";
                    whereBooking += " and bp.branch_id in @branch_ids ";
                    cteSingleTicket.Append(" and bp.branch_id in @branch_ids");
                    cteService.Append("  and pm.branch_id in @branch_ids ");
                    parameters.Add("@branch_ids", totalRevenueFilterDto.branch_ids);
                }

                // lấy doanh thu báo cáo cố định
                StringBuilder cteFixedRevune = new StringBuilder(@$"with payment_methods as (
                                                                  select 
                                                                      refer_id,
                                                                      group_concat(
                                                                        DISTINCT
                                                                        case 
                                                                          when payment_type_id = 1355 or payment_type ='cash' then 'cash'
                                                                          when payment_type_id = 1356 or payment_type ='bank_transfer' then 'bank_transfer'
                                                                          when payment_type_id = 8018 or payment_type ='pos' then 'pos'
                                                                          when payment_type_id = 9473 or payment_type ='card' then 'card'
                                                                          when payment_type_id = 30492 or payment_type ='point' then 'point'
                                                                          when payment_type_id = 31586 or payment_type ='wallet' then 'wallet'
                                                                          when payment_type_id = 33278 or payment_type ='card2' then 'card2'
                                                                          when payment_type_id = 41877 or payment_type ='viettin' then 'viettin'
                                                                          else 'other'
                                                                        end
                                                                      ) as payment_methods
                                                                  from gym_incomes
                                                                  where (refer_type = 'GYM_ORDER' or refer_type ='booking_pitch') and tenant_id = @tenant_id 
                                                                  group by refer_id
                                                                ),discounts as(
                                                                select bp.id , bp.code, bp.booking_type , bp.parent_id , bp.is_event , 
                                                            COALESCE(case 
 	                                                            when bp.is_event =1 then (select sum(distinct bp2.max_hour) from booking_pitches bp2 where bp2.parent_id  = bp.parent_id   and bp2.line_id is not null  and bp2.tenant_id = @tenant_id )
 	                                                            else (select sum(bp2.max_hour) from booking_pitches bp2 where bp2.parent_id  = bp.id  and bp2.parent_id is not null   and bp2.tenant_id = @tenant_id )
                                                                end,0) as max_hour,
                                                                bp.discount , bp.discount_type,
                                                                case 
 	                                                            when bp.is_event =1 then bp.unit_price 
 	                                                            else bp.total_amount 
                                                                end as total_amount,
                                                            COALESCE(case 
 	                                                            when bp.is_event =1 then 
 	                                                            (
 		                                                            case 
  			                                                            when bp.discount_type ='fixed' then bp.discount 
  			                                                            else bp.discount * bp.unit_price  /100
		                                                            end
	                                                            )
	                                                            else
	                                                            (
		                                                            case 
  			                                                            when bp.discount_type ='fixed' then bp.discount 
  			                                                            else bp.discount * bp.total_amount /100
		                                                            end
	                                                            )
                                                                end,0)
                                                                as discount_amount , COALESCE(bp.tax_amount,0) as tax_amount
                                                                from booking_pitches bp 
                                                                 where (bp.parent_id is null and bp.is_event =0)  or (bp.is_event =1 and bp.member_id is not null) and bp.tenant_id = @tenant_id
                                                            ),fixed_revenues as (
                                                                  select 
                                                                      o.id,
                                                                      o.order_code as code , 
                                                                      o.member_id, 
                                                                      m.full_name,
                                                                      o.total_order_discount as total_amount,
                                                                      ((o.total_order_discount * o.f_discount) / 100) + o.m_discount as discount_amount, 
                                                                      o.total_order_discount - (((o.total_order_discount * o.f_discount) / 100) + o.m_discount) as total_amount_before_vat,
                                                                      o.m_vat as VAT, 
                                                                      o.total_order as final_total_amount,
                                                                      t.num_rehearsal as quantity,
                                                                      COALESCE(pm.payment_methods,'unpaid') as payment_method,
                                                                      b.name as branch_name
                                                                  from orders o 
                                                                  join tableprices t on o.table_price_id = t.id and t.is_hour_rehearsal = 1
                                                                  left join members m on m.id = o.member_id 
                                                                  left join payment_methods pm on pm.refer_id = o.id
                                                                  left join branches b on b.id = o.branch_id 
                                                                  where o.tenant_id = @tenant_id {whereOrder}
                                                                  union 
                                                                  select 
                                                                  	   bp.id ,
                                                                  	   bp.code ,
                                                                  	   bp.member_id ,
                                                                  	   m.full_name  ,
                                                                  	   d.total_amount ,
                                                                  	   d.discount_amount ,
																	   d.total_amount -d.discount_amount  as total_amount_before_vat, 
																	   d.tax_amount as VAT,
																	   bp.final_total_amount ,
																	   d.max_hour  as quantity,
																	   COALESCE(pm.payment_methods,'unpaid') as payment_method,
                                                                       b.name as branch_name
																 from booking_pitches bp
																 join discounts d on d.id = bp.id
																 left join members m on m.id = bp.member_id  
    															 left join payment_methods pm on pm.refer_id = bp.id
                                                                 left join branches b on b.id = bp.branch_id 
																 where bp.tenant_id = @tenant_id and bp.order_id is null and bp.is_month =1 {whereBooking}  ");
                string selectFixedRevenue = " )select * from fixed_revenues ";
                string sumFixedRevenue = " )select sum(quantity) as sum_quantity , sum(final_total_amount) as sum_final_amount from fixed_revenues";

                List<TotalRevenueBookingResDto> fixedRevenueRaw;
                List<TotalRevenueBookingResDto> singleTicketRaw;
                List<TotalRevenueServiceResDto> serviceRaw;
                TotalRevenueSummaryResDto summaryFixedRaw;
                TotalRevenueSummaryResDto summarySingleTicketRaw;
                TotalRevenueSummaryResDto summaryServiceRaw;
                string sql = cteFixedRevune + selectFixedRevenue + ";" + cteFixedRevune + sumFixedRevenue
                            + ";" + cteSingleTicket + selectSingleTicketRevenue + ";" + cteSingleTicket + sumSingleTicketRevenue
                            + ";" + cteService + selectService + ";" + cteService + sumService;
                using (var multi = await _dbConnection.QueryMultipleAsync(sql, parameters))
                {
                    fixedRevenueRaw = (await multi.ReadAsync<TotalRevenueBookingResDto>()).ToList();
                    summaryFixedRaw = await multi.ReadFirstOrDefaultAsync<TotalRevenueSummaryResDto>();
                    singleTicketRaw = (await multi.ReadAsync<TotalRevenueBookingResDto>()).ToList();
                    summarySingleTicketRaw = await multi.ReadFirstOrDefaultAsync<TotalRevenueSummaryResDto>();
                    serviceRaw = (await multi.ReadAsync<TotalRevenueServiceResDto>()).ToList();
                    summaryServiceRaw = await multi.ReadFirstOrDefaultAsync<TotalRevenueSummaryResDto>();
                }
                var fixedRevenueRawIndex = fixedRevenueRaw.Select((item, index) =>
                {
                    item.stt = index + 1; // đánh số từ 1
                    return item;
                }).ToList();
                var singleTicketRawIndex = singleTicketRaw.Select((item, index) =>
                {
                    item.stt = index + 1; // đánh số từ 1
                    return item;
                }).ToList();

                var serviceRawIndex = serviceRaw.GroupBy(x => new { x.id, x.code, x.member_id })
                                                .Select((group, index) =>
                                                {
                                                    // Gán số thứ tự theo nhóm đơn hàng
                                                    int stt = index + 1;

                                                    // Cập nhật stt cho từng item trong nhóm
                                                    foreach (var item in group)
                                                    {
                                                        item.stt = stt;
                                                    }

                                                    return group;
                                                })
                                                .SelectMany(g => g) // Gộp lại thành 1 danh sách
                                                .ToList();
                //var serviceRawIndex = serviceRaw
                //                    .GroupBy(x => new { x.id, x.code, x.member_id })
                //                    .SelectMany((group, groupIndex) =>
                //                    {
                //                        int sttDon = (int)groupIndex + 1; // số thứ tự đơn hàng
                //                        var items = group.ToList();

                //                        // Nếu đơn chỉ có 1 sản phẩm
                //                        if (items.Count == 1)
                //                        {
                //                            items[0].stt = $"{sttDon}";
                //                        }
                //                        else
                //                        {
                //                            for (int i = 0; i < items.Count; i++)
                //                            {
                //                                items[i].stt = $"{sttDon}.{i + 1}";
                //                            }
                //                        }

                //                        return items;
                //                    })
                //                    .ToList();

                return System.Text.Json.JsonSerializer.Serialize(new
                {
                    meta = metaResponse,
                    request = totalRevenueFilterDto,
                    summary = new
                    {
                        summary_fixed_revenue = summaryFixedRaw,
                        summary_single_ticket_revenue = summarySingleTicketRaw,
                        summary_service_revenue = summaryServiceRaw,
                    },
                    data = new
                    {
                        fixed_revenue = fixedRevenueRawIndex,
                        single_ticket_revenue = singleTicketRawIndex,
                        service_revenue = serviceRawIndex,
                    }
                });
            }
            catch (Exception ex)
            {
                // Gán giá trị cho metaResponse
                metaResponse.status_code = 1;
                metaResponse.message = $"Lỗi catch: {ex.Message} | StackTrace: {ex.StackTrace}";
                _logger.LogError($"Lỗi catch: {ex}");

                var errorResult = new
                {
                    meta = metaResponse,
                    request = totalRevenueFilterDto,
                    data = new List<object>()
                };

                return System.Text.Json.JsonSerializer.Serialize(errorResult);
            }
            throw new NotImplementedException();
        }
    }
}
