using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.Json;
using Dapper;
using GolfService.Application.Common.Dtos;
using GolfService.Application.Common.Dtos.Booking_pitch.RequestDto;
using GolfService.Application.Common.Dtos.Booking_pitch.Response;
using GolfService.Application.Common.Dtos.Product;
using GolfService.Application.Common.Interfaces.Booking_pitch;
using GolfService.Infrastructure.Helper.booking_pitchs;
using GolfService.Infrastructure.Helper.Common;
using GolfService.Share.SeeWork;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace GolfService.Infrastructure.Persistence.Repositories.Booking_pitch
{
    public class ListBookingScheduleRepositories : IListBookingScheduleRepositories
    {
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly IDbConnection _dbConnection;
        private readonly ILogger<ListBookingScheduleRepositories> _logger;
        public ListBookingScheduleRepositories(IHttpContextAccessor httpContextAccessor, IDbConnection dbConnection, ILogger<ListBookingScheduleRepositories> logger)
        {
            _httpContextAccessor = httpContextAccessor;
            _dbConnection = dbConnection;
            _logger = logger;
        }

        public async Task<string> DetailDayBookingScheduleAsync(string code, CancellationToken cancellation)
        {
            MetaRespones metaResponse = new MetaRespones();
            try
            {
                // Lấy giá trị header
                var header = GetValueHeader.GetData(_httpContextAccessor.HttpContext.Request);
                // Kiểm tra xem header có null hay không
                if (string.IsNullOrEmpty(header.TenantId) || string.IsNullOrEmpty(header.UserId))
                {
                    bool isLocalhost = _httpContextAccessor.HttpContext.Request.Host.Host.Contains("localhost");
                    if (!isLocalhost)
                    {
                        metaResponse.status_code = 1;
                        metaResponse.message = (string.IsNullOrEmpty(header.TenantId) == true ? "tenant_Id is required." : "") +
                                               (string.IsNullOrEmpty(header.UserId) == true ? " user_Id is required." : "");

                        return JsonSerializer.Serialize(new
                        {
                            meta = metaResponse,
                            data = new object()
                        });
                    }
                }
                uint user_id = string.IsNullOrEmpty(header.UserId) == true ? (uint)21 : uint.Parse(header.UserId);

                await CancelBookingScheduleApp.Execute( _dbConnection, code: code, UserId: user_id);
                string DetailBookingScheduleQuery = @" with service_payments as(
                                                   select t.id,t.invoice_no ,t.refer_id , 
                                                COALESCE(sum(case
                                                	when tp.payment_type = 'in_come' then tp.amount
                                                	else 0 - tp.amount
                                                end
                                                ),0) as paid,
                                                t.final_total as service_amount ,bp.id as booking_pitch_id
                                                from transactions t
                                                left join transaction_payments tp on tp.transaction_id  = t.id 
                                                join booking_pitches bp  on ((bp.id = t.refer_id and t.refer_type ='App\\Models\\Booking\\BookingPitch' ) or (t.id = bp.transaction_id )) and  bp.code = @code  and t.tenant_id =@TenantId 
                                                group by t.id ) ,
                                                booking_payments as ( select gi.member_id , gi.refer_id , sum(gi.total_money) as member_payment  from gym_incomes  gi 
                                                 join booking_pitches bp on bp.id = gi.refer_id and gi.refer_type ='booking_pitch' and bp.code =@code 
                                                and gi.tenant_id  = @TenantId  GROUP BY gi.member_id , gi.refer_id )
                                                select bp.id,bp.code , CONCAT(m.first_name ,' ',m.last_name ) as  member_name,m.code as member_code ,bp.member_id, m.tel, bp.employee_id , 
                                                bp.user_id,CONCAT(u.firstname,' ' , u.lastname ) as user_name , bp.branch_id ,
                                                ll.name as line,line_id,bp.tenant_id,
                                                DATE_FORMAT(bp.start_date,'%d-%m-%Y') as start_date,
                                                DATE_FORMAT(bp.end_date,'%d-%m-%Y') as end_date,
                                                bp.time_end ,bp.time_start,bp.max_hour, bp.total_amount, bp.booking_type,
                                                case 
                                                	when s.booking_pitch_id is null then(
	                                                case 
	                                                	when COALESCE(bp.final_total_amount,0) <= COALESCE(bpay.member_payment,0)  and bp.parent_id is null then 'paid'
                                                		when COALESCE(bp.final_total_amount,0) > COALESCE(bpay.member_payment,0)  and bp.parent_id is null then 'unpaid'
                                                    	else null
	                                                end)
	                                                else (
	                                                	case 
	                                                	 	when COALESCE(bp.final_total_amount,0) <= COALESCE(bpay.member_payment,0)  and bp.parent_id is null 
	                                                	 		and  COALESCE(s.service_amount,0) <= s.paid and s.booking_pitch_id  is not null then 'paid'
	                                                	 	else 'unpaid'
	                                               	    end                                                
	                                                )
                                                end as status,
                                                case 
                                                	when bp.parent_id is null then bp.final_total_amount - COALESCE(bpay.member_payment ,0) 
                                                	else null
                                                end as customer_due_amount , 
                                                case 
                                                	when bp.is_day  = 1  then 'day_order'
                                                    when bp.is_fixed =1 then 'fixed_order'
                                                    When bp.is_event =1 then 'event_order'
                                                    else ''
                                                end as sub_type ,  bp.parent_id,bp.note,
                                                COALESCE(bpay.member_payment ,0) as member_payment, bp.deposit_amount, bp.total_amount , bp.discount , bp.discount_type , ll.category_id
                                                ,bpp.id as price_id , bpp.name as price_name , bpp.price as price_line ,bpp.time_from,bpp.time_to, bpp.is_mon as is_mon_price ,bpp.is_tus as is_tus_price,
                                                bpp.is_wed as is_wed_price ,bpp.is_thurs as is_thurs_price , bpp.is_fri as is_fri_price ,bpp.is_sat as is_sat_price , bpp.is_sun as is_sun_price ,
                                                bp.quantity_ticket_min , bp.quantity_ticket_max , bp.quantity_ticket , bp.revenue_max, bp.unit_price, 
                                                COALESCE(s.service_amount,0) as service_amount, s.id as transaction_id, bp.created_at , bp.updated_at , 
                                                bp.is_mon, bp.is_tus, bp.is_wed, bp.is_thurs, bp.is_fri, bp.is_sat, bp.is_sun, bp.level, bp.label, bp.tax_id , bp.tax_amount, bp.final_total_amount, bp.is_export, bp.order_id ,
                                                bp.is_cancel, bp.is_discount_area,  bp.transfer_id, s.paid as member_service_paid , m.level  as member_level
                                                from booking_pitches bp 
                                                left join line_list ll on  ll.id = bp.line_id
                                                left join members m on m.id = bp.member_id
                                                left join service_payments  s on s.booking_pitch_id = bp.id
                                                left join users u on u.id = bp.user_id
                                                left join booking_pitch_prices  bpp on bpp.category_id  = ll.category_id
                                                left join booking_payments bpay on bp.id = bpay.refer_id
                                                WHERE  bp.tenant_id = @TenantId 
                                                and bp.code = @code  order  by bp.id";

                string serviceQuery = @"  select bp.id  as booking_pitch_id, bp.code ,tsl.id as transaction_sell_line_id, tsl.product_id, p.name, tsl.unit_price, u.actual_name, tsl.quantity, 
                                        tsl.f_convert, tsl.id_sort, tsl.line_discount_amount,tsl.line_discount_type,
                                        tsl.sell_line_note , tsl.variation_id, tsl.tax_id, tsl.item_tax  as tax_amount
                                        from transactions t 
                                        join booking_pitches bp  on ((bp.id = t.refer_id and t.refer_type ='App\\Models\\Booking\\BookingPitch' ) or (t.id = bp.transaction_id )) and bp.code = @code  and t.tenant_id =@TenantId
                                        join transaction_sell_lines tsl on tsl.transaction_id  = t.id   
                                        join products p on p.id = tsl.product_id
                                        join units u on u.id = p.unit_id 
                                        where bp.code = @code";

                string tablePriceQuery = @"select bpp.id, bpp.name,bpp.price,bpp.time_from,bpp.time_to, bpp.is_mon,bpp.is_tus,bpp.is_wed ,bpp.is_thurs,
                                        bpp.is_fri ,bpp.is_sat , bpp.is_sun , bpp.category_id from  booking_pitch_prices bpp 
                                        join categories c on c.id=bpp.category_id
                                        where c.category_type ='group_pitch' and c.tenant_id = @TenantId";

                string transactionQuery = @"select t.id as transaction_id, t.invoice_no ,t.refer_id as booking_id ,bp.code as booking_code, tsl.product_id, p.name, u.actual_name , p.code, 
                                           tsl.quantity, tsl.unit_price , tsl.line_discount_type , tsl.line_discount_amount ,tsl.tax_id , tsl.item_tax , t.final_total, t.payment_status,
                                           t.store_id , t.transaction_date , t.total_before_tax , t.status  , t.tax_amount,
                                           p.enable_stock , p.type  as product_type, tsl.sell_line_note , tsl.variation_id , tsl.id_sort ,tsl.is_promotion ,
                                           p.unit_id , tsl.id as transaction_sell_lines_id , tsl.lot_no_line_id , tsl.lot_numbers , tsl.promotion_detail_id , 
                                           tsl.f_convert
                                           from transactions t
                                           join transaction_sell_lines tsl on tsl.transaction_id  = t.id  
                                           join products p on p.id = tsl.product_id
                                            left join units u on  u.id= p.unit_id
                                           join booking_pitches bp on ((bp.id = t.refer_id and t.refer_type ='App\\Models\\Booking\\BookingPitch' ) or (t.id = bp.transaction_id ))
                                           and bp.code = @code  and t.tenant_id =@TenantId ";


                var parameters = new DynamicParameters();
                parameters.Add("@code", code);
                parameters.Add("@TenantId", string.IsNullOrEmpty(header.TenantId) == true ? 1 : header.TenantId); // Giả sử tenant_id là 1, có thể thay đổi theo yêu cầu

                List<DetailBookingScheduleResDto> rawDetailBookingSchedule ;
                List<ProductResDto> serviceList ;
                List<TablePriceResDto> tablePriceResDto;
                List<dynamic> transactionList = new List<dynamic>();
                using (var multi = await _dbConnection.QueryMultipleAsync(DetailBookingScheduleQuery + ";" + serviceQuery + "; " + tablePriceQuery+";"+ transactionQuery, parameters))
                {
                    rawDetailBookingSchedule = (await multi.ReadAsync<DetailBookingScheduleResDto>()).ToList();
                    serviceList = (await multi.ReadAsync<ProductResDto>()).ToList();
                    tablePriceResDto = (await multi.ReadAsync<TablePriceResDto>()).ToList();
                    transactionList = (await multi.ReadAsync<dynamic>()).ToList();
                }
                    
                //var grouped = rawDetailBookingSchedule
                //              .GroupBy(x => new
                //              {
                //                  x.code,
                //                  x.member_name,
                //                  x.start_date,
                //                  x.tel,
                //                  x.branch_name
                //              })
                //              .Select(g => new
                //              {
                //                  code = g.Key.code,
                //                  member_name = g.Key.member_name,
                //                  start_date = g.Key.start_date,
                //                  tel = g.Key.tel,
                //                  branch_name = g.Key.branch_name,
                //                  created_at = g.FirstOrDefault()?.created_at,
                //                  total_amount = g.FirstOrDefault()?.total_amount,
                //                  deposit_amount = g.FirstOrDefault()?.deposit_amount,
                //                  member_payment = g.FirstOrDefault()?.member_payment,
                //                  customer_amount_due = g.FirstOrDefault()?.customer_amount_due,
                //                  note = g.FirstOrDefault()?.note,
                //                  detail = g.Where(x => x.line != null)
                //                  .Select(x => new
                //                  {
                //                      line = x.line,
                //                      start_date= x.start_date,
                //                      end_date = x.start_date, 
                //                      time_start = x.time_start,
                //                      time_end = x.time_end
                //                  }).ToList()
                //              }).ToList();
                var transactionGroup = transactionList.GroupBy(t => new { 
                    t.transaction_id, t.invoice_no, t.booking_id, t.final_total,
                    t.booking_code, t.payment_status,
                    t.store_id, t.transaction_date, t.total_before_tax,
                    t.status, t.tax_amount
                })
                    .Select(g => new
                    {
                        transaction_id = g.Key.transaction_id,
                        invoice_no = g.Key.invoice_no,
                        booking_id = g.Key.booking_id,
                        final_total = g.Key.final_total,
                        booking_code = g.Key.booking_code,
                        payment_status= g.Key.payment_status,
                        store_id = g.Key.store_id,
                        transaction_date = g.Key.transaction_date,
                        total_before_tax = g.Key.total_before_tax,
                        status = g.Key.status,
                        tax_amount = g.Key.tax_amount,
                        products = g.Select(p => new
                        {
                            p.product_id,
                            product_name =  p.name,
                            p.actual_name,
                            p.quantity,
                            p.unit_price,
                            p.line_discount_type,
                            p.line_discount_amount,
                            p.tax_id,
                            p.item_tax,
                            p.enable_stock,
                            p.product_type,
                            p.sell_line_note,
                            p.variation_id,
                            p.id_sort,
                            p.is_promotion,
                            p.unit_id, 
                            p.transaction_sell_lines_id,
                            p.lot_no_line_id,
                            p.lot_numbers,
                            p.promotion_detail_id,
                            p.f_convert
                        }).ToList()
                    }).ToList(); 



                var culture = new System.Globalization.CultureInfo("vi-VN");
                var grouped = rawDetailBookingSchedule
                    .GroupBy(x => new {x.code})
                    .Select(g => new
                    {
                        booking_parent_id = g.FirstOrDefault()?.id,
                        code = g.Key.code,
                        member_name = g.FirstOrDefault()?.member_name,
                        member_id = g.FirstOrDefault()?.member_id,
                        member_level = g.FirstOrDefault()?.member_level,
                        member_code = g.FirstOrDefault()?.member_code,
                        tel = g.FirstOrDefault()?.tel,
                        start_date = g.FirstOrDefault()?.start_date,
                        end_date = g.FirstOrDefault()?.end_date,
                        status = g.FirstOrDefault()?.status,
                        sub_type = g.FirstOrDefault()?.sub_type,
                        booking_type = g.FirstOrDefault()?.booking_type,
                        member_payment = g.Where(x=>x.parent_id==null).FirstOrDefault()?.member_payment,
                        deposit_amount = g.Where(x => x.parent_id == null).FirstOrDefault()?.deposit_amount,
                        discount = g.Where(x => x.parent_id == null).FirstOrDefault()?.discount,
                        discount_type = g.Where(x => x.parent_id == null).FirstOrDefault()?.discount_type,
                        employee_id = g.FirstOrDefault()?.employee_id,
                        user_id = g.FirstOrDefault()?.user_id,
                        branch_id = g.FirstOrDefault()?.branch_id,
                        user_name = g.FirstOrDefault()?.user_name,
                        tenant_id = g.FirstOrDefault()?.tenant_id,
                        note = g.FirstOrDefault()?.note,
                        service_amount = g.FirstOrDefault()?.service_amount,
                        customer_due_amount = g.FirstOrDefault()?.customer_due_amount,  // khách nợ tiền sân 
                        transaction_id = g.Where(x => x.parent_id == null).FirstOrDefault()?.transaction_id, 
                        total_amount = g.Where(x => x.parent_id == null).FirstOrDefault()?.total_amount,
                        created_at = g.FirstOrDefault()?.created_at,
                        updated_at = g.FirstOrDefault()?.updated_at,
                        is_mon = g.FirstOrDefault()?.is_mon,
                        is_tus= g.FirstOrDefault()?.is_tus,
                        is_wed=g.FirstOrDefault()?.is_wed,
                        is_thurs=g.FirstOrDefault()?.is_thurs,
                        is_fri=g.FirstOrDefault()?.is_fri,
                        is_sat=g.FirstOrDefault()?.is_sat,
                        is_sun=g.FirstOrDefault()?.is_sun,
                        tax_id = g.FirstOrDefault()?.tax_id,
                        tax_amount = g.FirstOrDefault()?.tax_amount,
                        final_total_amount = g.Where(x => x.parent_id == null).FirstOrDefault()?.final_total_amount, // số tiền khách cần thanh toán tiền sân 
                        member_service_paid = g.Where(x => x.parent_id == null).FirstOrDefault()?.member_service_paid, // số tiền khách đã thanh toán dịch vụ
                        transaction = transactionGroup.Where(t => t.booking_code == g.Key.code).FirstOrDefault(),
                        is_export = g.Where(x => x.member_id !=null && x.booking_type!="event_booking").FirstOrDefault()?.is_export,
                        order_id= g.FirstOrDefault(x => x.member_id != null && x.parent_id == null)?.order_id,
                        is_cancel = g.Where(x => x.parent_id == null).FirstOrDefault()?.is_cancel,
                        is_discount_area = g.Where(x=>x.parent_id == null).FirstOrDefault().is_discount_area,
                        event_info = new
                        {
                            quantity_ticket_max = g.FirstOrDefault()?.quantity_ticket_max,
                            quantity_ticket_min = g.FirstOrDefault()?.quantity_ticket_min,
                            revenue_max = g.FirstOrDefault()?.revenue_max,
                            level = g.FirstOrDefault()?.level,
                            label = g.FirstOrDefault()?.label,
                            unit_price = g.FirstOrDefault()?.unit_price,
                            remaining_tickets = (g.FirstOrDefault()?.quantity_ticket_max ?? 0)  - g.Where(x => x.member_id != null && x.is_cancel==0).Sum(x => x.quantity_ticket ?? 0)
                        },

                        member_events = g.Where(x => x.member_id != null && x.booking_type == "event_booking").Select(s =>  new
                        {
                            s.id,
                            s.member_id,
                            s.member_code,
                            s.member_name, 
                            s.tel,
                            s.unit_price,
                            s.quantity_ticket,
                            s.discount,
                            s.discount_type,
                            s.tax_id,
                            s.tax_amount,
                            s.deposit_amount,
                            total_paid_amount = s.member_payment,
                            final_total_amount= s.final_total_amount,
                            s.is_export,
                            s.is_cancel,
                        }).ToList(),
                        detail = g
                            .Where(x => x.line_id != null)
                            .GroupBy(x => new { x.line_id, x.line, x.time_start, x.time_end ,x.max_hour, x.category_id,x.total_amount })
                            .Select(gr =>
                            {
                                var dayOfWeeks = gr
                                    .Select(x =>
                                    {
                                        if (DateTime.TryParseExact(x.start_date, "dd-MM-yyyy", culture, DateTimeStyles.None, out DateTime d))
                                            return d.DayOfWeek.ToString(); // Monday, Tuesday, ...
                                        return null;
                                    })
                                    .Where(x => x != null)
                                    .Distinct()
                                    .ToList();

                                var startDates = gr
                                    .Select(x => DateTime.ParseExact(x.start_date, "dd-MM-yyyy", culture))
                                    .ToList();

                                var endDates = gr
                                    .Select(x => DateTime.ParseExact(x.end_date, "dd-MM-yyyy", culture))
                                    .ToList();

                                return new
                                {
                                    line_id = gr.Key.line_id,
                                    line = gr.Key.line,
                                    category_id= gr.Key.category_id,
                                    // Thêm mảng prices ở ngay dưới category_id
                                    prices = gr
                                    .Where(x => x.price_id != null)
                                    .Select(x => new
                                    {
                                        price_id = x.price_id,
                                        name = x.price_name,
                                        price = x.price_line,
                                        time_from = x.time_from,
                                        time_to = x.time_to,
                                        is_mon = x.is_mon_price,
                                        is_tus = x.is_tus_price,
                                        is_wed = x.is_wed_price,
                                        is_thurs = x.is_thurs_price,
                                        is_fri = x.is_fri_price,
                                        is_sat = x.is_sat_price,
                                        is_sun = x.is_sun_price

                                    })
                                    .Distinct()
                                    .ToList(),
                                    time_start = gr.Key.time_start,
                                    time_end = gr.Key.time_end,
                                    max_hour= gr.Key.max_hour,
                                    total_amount = gr.Key.total_amount,
                                    start_date = startDates.Min().ToString("dd-MM-yyyy"),
                                    end_date = endDates.Max().ToString("dd-MM-yyyy"),
                                    day_of_week = dayOfWeeks,
                                    booking_ids = gr.Select(
                                        x =>new {id= x.id,
                                        start_date=x.start_date, 
                                        x.is_cancel,
                                        x.transfer_id,
                                        is_transfer = g.Any(y => y.transfer_id == x.id) ? 1 : 0
                                    }).Distinct()
                                    .ToList(),
                                    dates = gr.Select(x => x.start_date)
                                            .Distinct()
                                            .OrderBy(dateStr => DateTime.ParseExact(dateStr, "dd-MM-yyyy", culture))
                                            .ToList()
                                };
                            }).ToList()
                    }).ToList();
                var groupedServiceList = serviceList
                .GroupBy(s => new { s.booking_pitch_id, s.code })
                .Select(g=> new
                {
                    booking_pitch_id = g.Key.booking_pitch_id,
                    code = g.Key.code,

                    products = g.Select(s => new
                    {
                        s.transaction_sell_line_id,
                        s.product_id,
                        s.name,
                        s.unit_price,
                        s.actual_name,
                        s.quantity,
                        s.f_convert,
                        s.id_sort,
                        s.line_discount_amount,
                        s.line_discount_type,
                        //s.product_type,
                        s.sell_line_note,
                        s.variation_id,
                        s.tax_id,
                        s.tax_amount
                    }).ToList()
                }).ToList();

                var result = new
                {
                    meta = new
                    {
                        metaResponse.status_code,
                        metaResponse.message,
                    },
                    data  = grouped.FirstOrDefault(),
                    //data = new { data = grouped.FirstOrDefault(), tablePriceResDto },
                    services = groupedServiceList.FirstOrDefault()?? new object()

                };
                return JsonSerializer.Serialize(result);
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
                    data = new List<object>()
                };

                return JsonSerializer.Serialize(errorResult);
            }
        }

        public async Task<string> ListDayBookingScheduleAsync(BookingScheduleFilterDto baseRequestDto, CancellationToken cancellation)
        {
            MetaRespones metaResponse = new MetaRespones();
            try
            {
                // Lấy giá trị header
                var header = GetValueHeader.GetData(_httpContextAccessor.HttpContext.Request);
                // Kiểm tra xem header có null hay không
                if (string.IsNullOrEmpty(header.TenantId) || string.IsNullOrEmpty(header.UserId))
                {
                    bool isLocalhost = _httpContextAccessor.HttpContext.Request.Host.Host.Contains("localhost");
                    if (!isLocalhost)
                    {
                        metaResponse.status_code = 1;
                        metaResponse.message =(string.IsNullOrEmpty(header.TenantId) == true ? "tenant_Id is required." : "")+
                                               (string.IsNullOrEmpty(header.UserId) == true ? " user_Id is required." : "");

                        return JsonSerializer.Serialize(new
                        {
                            meta = metaResponse,
                            data = new List<object>()
                        });
                    }
                }
                else
                {
                    baseRequestDto.tenant_id = string.IsNullOrEmpty(header.TenantId) != true ? int.Parse(header.TenantId) : null;
                }
                var request = _httpContextAccessor.HttpContext.Request;
                string fullUrl = $"{request.Scheme}://{request.Host}{request.Path}";

                int offset = (baseRequestDto.page - 1) * baseRequestDto.pageLimit;
                // gọi hàm tự động hủy 
                uint user_id = string.IsNullOrEmpty(header.UserId) == true ? (uint)21 : uint.Parse(header.UserId);
                await CancelBookingScheduleApp.Execute(_dbConnection, baseRequestDto.fromDate, baseRequestDto.toDate,  " and bp.created_at >= @StartDate  and bp.created_at <= @EndDate", UserId:user_id);

                // xu ly du lieu

                string PagingQuery = @"select DISTINCT  (bp.code)  from booking_pitches bp 
                                    WHERE bp.tenant_id = @TenantId 
                                    and (bp.parent_id is null ) ";

                string LimitQuery = @" LIMIT @pageSize OFFSET @offset";

                string totalRecordsQuery = @"select count(DISTINCT bp.code) from booking_pitches bp 
                                            WHERE  bp.tenant_id = @TenantId and (bp.parent_id is null) ";

                string bookingScheduleQuery = @" with service_payments as(
                                                   select t.id,t.invoice_no ,t.refer_id, t.final_total , 
                                                COALESCE(sum(case
                                                	when tp.payment_type = 'in_come' then tp.amount
                                                	else 0 - tp.amount
                                                end
                                                ),0) as paid,
                                                t.final_total as service_amount ,bp.id as booking_pitch_id
                                                from transactions t
                                                left join transaction_payments tp on tp.transaction_id  = t.id 
                                                join booking_pitches bp  on ((bp.id = t.refer_id and t.refer_type ='App\\Models\\Booking\\BookingPitch' ) or (t.id = bp.transaction_id )) 
                                                and bp.code in @codes  and t.tenant_id =@TenantId 
                                                group by t.id ) ,
                                                 booking_payments as ( select gi.member_id , gi.refer_id , sum(gi.total_money) as member_payment  from gym_incomes  gi 
                                                join booking_pitches bp on bp.id = gi.refer_id and gi.refer_type ='booking_pitch' and bp.code in @codes 
                                                and gi.tenant_id  = @TenantId  GROUP BY gi.member_id , gi.refer_id )
                                                select bp.id,bp.code , CONCAT(m.first_name ,' ',m.last_name ) as  member_name,
                                                ll.name as line,line_id,
                                                DATE_FORMAT(bp.start_date,'%d-%m-%Y') as start_date,
                                                DATE_FORMAT(bp.end_date,'%d-%m-%Y') as end_date,
                                                bp.time_end ,bp.time_start, bp.booking_type,
                                                case 
	                                                 when bp.is_cancel= 1 then 'cancel'
	                                                when bp.is_app = 1 then bp.payment_status_app 
	                                                when bp.is_event = 1 then (
	                                                case 
	                                                	when COALESCE(bp.member_payment,0) >=  bp.final_total_amount  and bp.member_id  is not null  then 'paid'
                                                    	else 'unpaid'
	                                                end  )
                                                	when s.booking_pitch_id is null then(
	                                                case 
	                                                	when COALESCE(bp.final_total_amount ,0) <= COALESCE(bpay.member_payment,0)  and bp.parent_id is null then 'paid'
                                                		when (COALESCE(bp.final_total_amount ,0) > COALESCE(bpay.member_payment,0) and COALESCE(bpay.member_payment ,0) >0)   and bp.parent_id is null then 'partial'
                                                		when 0 = COALESCE(bp.member_payment,0)  and bp.parent_id is null then 'unpaid'
                                                    	else null
	                                                end)
	                                                else (
	                                                	case 
	                                                	 	when COALESCE(bp.final_total_amount,0) <= COALESCE(bpay.member_payment,0)  and bp.parent_id is null 
	                                                	 		and COALESCE(s.service_amount,0) = COALESCE(s.final_total,0) and s.booking_pitch_id  is not null and s.final_total <= COALESCE(s.paid,0) then 'paid'
	                                                	 	when  COALESCE(bpay.member_payment,0) =0 
	                                                	 	and bp.parent_id is null and s.booking_pitch_id  is not null and  COALESCE(s.paid,0) =0 then 'unpaid'
	                                                	 	else 'partial'
	                                               	    end                                                
	                                                )
                                                end as status,
                                                case 
                                                	when bp.is_day  = 1  then 'day_order'
                                                    when bp.is_fixed =1 then 'fixed_order'
                                                    When bp.is_event =1 then 'event_order'
                                                    else ''
                                                end as sub_type  , bp.note, bp.level, bp.label,bp.unit_price, bp.created_at, bp.updated_at, bp.is_export, bp.member_id, bp.order_id, bp.is_cancel, bp.parent_id , bp.branch_id
                                                from booking_pitches bp 
                                                left join line_list ll on  ll.id = bp.line_id
                                                left join service_payments  s on s.booking_pitch_id = bp.id
                                                left join members m on m.id = bp.member_id
                                                left join booking_payments bpay on bp.id = bpay.refer_id
                                                WHERE  bp.tenant_id = @TenantId 
                                                and bp.code in @codes  
                                                ";


                string sortQuery = "  order by  bp.updated_at desc, bp.id asc";

                string cteRevenueQuery = @" with sell_orders as (
                                        select t.id as transaction_id ,t.invoice_no, t.refer_id  , t.sub_type , 
                                        COALESCE(sum(case
                                                	when tp.payment_type = 'in_come' then tp.amount
                                                	else 0 - tp.amount
                                                end),0) as amount, tp.payment_type, t.final_total , bp.id as booking_pitch_id
                                        from transaction_payments tp
										right join transactions t on t.id = tp.transaction_id 
										right join booking_pitches bp on ((bp.id = t.refer_id and t.refer_type ='App\\Models\\Booking\\BookingPitch' ) or (t.id = bp.transaction_id )) 
                                        and bp.code in @codes  and t.tenant_id =@TenantId 
                                        group by t.id
                                    ),
                                    booking_payments as ( select gi.member_id , gi.refer_id , sum(gi.total_money) as member_payment  from gym_incomes  gi
                                    join booking_pitches bp on bp.id = gi.refer_id and gi.refer_type ='booking_pitch' and bp.code in @codes 
                                    and gi.tenant_id  = @TenantId   GROUP BY gi.member_id , gi.refer_id )
                                    ,revenue as(select bp.id as booking_id, bp.code , bpay.member_payment,
                                    bp.final_total_amount,  so.transaction_id , COALESCE(so.amount,0) as member_payment_service,
                                    COALESCE(so.final_total,0) as total_amount_service , bp.final_total_amount + COALESCE(so.final_total,0) as total_amount,
                                    COALESCE(so.amount,0)+ COALESCE(bpay.member_payment,0) as member_paid , 
                                    bp.final_total_amount + COALESCE(so.final_total,0) - (COALESCE(so.amount,0)+ COALESCE(bpay.member_payment,0)) as member_debit
                                    from booking_pitches bp  
                                    left join sell_orders so on so.booking_pitch_id = bp.id 
                                    left join booking_payments bpay on bp.id = bpay.refer_id
                                    where bp.parent_id  is null and bp.order_id is null ";

                string selectRevenueQuery = @" )select * from revenue where code in @codes ";

                string summaryRevenueQuery = @" )select count(bp.code) as total_records, 
                                                sum(member_payment_service) as total_member_payment_service, sum(total_amount_service) as total_amount_service,
                                                sum(total_amount) as total_amount, sum(member_debit) as total_member_debit from revenue bp ";
                string memberEventQuerry = @"select bp.id , bp.parent_id  from booking_pitches bp
                                                where bp.is_event = 1 and bp.member_id  is not null and bp.code in @codes and bp.tenant_id = @TenantId";
                // Resolve TenantId: prefer query > header > default
                var tenantId = baseRequestDto.tenant_id > 0
                    ? baseRequestDto.tenant_id
                    : (string.IsNullOrEmpty(header.TenantId) ? 1 : int.Parse(header.TenantId));

                // Build filters
                var whereQuery = new StringBuilder("");
                if (!string.IsNullOrEmpty(baseRequestDto.fromDate) && !string.IsNullOrEmpty(baseRequestDto.toDate))
                {
                    whereQuery.Append(" and bp.created_at >= @StartDate  and bp.created_at <= @EndDate ");
                }
                if (baseRequestDto.is_day && !baseRequestDto.is_fixed && !baseRequestDto.is_event)
                    whereQuery.Append(" and bp.is_day = 1 ");
                if (baseRequestDto.is_fixed && !baseRequestDto.is_day && !baseRequestDto.is_event)
                    whereQuery.Append(" and bp.is_fixed = 1 ");
                if (baseRequestDto.is_event && !baseRequestDto.is_day && !baseRequestDto.is_fixed)
                    whereQuery.Append(" and bp.is_event = 1 ");

                // IMPORTANT: member filter must check ANY row with same code (parents of events often have member_id NULL)
                if (baseRequestDto.member_ids != null && baseRequestDto.member_ids.Any())
                {
                    whereQuery.Append(@" and exists (
                                        select 1 from booking_pitches c
                                        where c.code = bp.code and c.tenant_id = bp.tenant_id and c.member_id in @member_ids ) ");
                }
                
                var parameters = new DynamicParameters();
                parameters.Add("@StartDate", $"{baseRequestDto.fromDate} 00:00:00");
                parameters.Add("@EndDate", $"{baseRequestDto.toDate} 23:59:59");
                parameters.Add("@TenantId", tenantId);
                parameters.Add("@pageSize", baseRequestDto.pageLimit);
                parameters.Add("@offset", offset);
                if (baseRequestDto.member_ids != null && baseRequestDto.member_ids.Any())
                    parameters.Add("@member_ids", baseRequestDto.member_ids);
                if (baseRequestDto.branch_ids != null && baseRequestDto.branch_ids.Any())
                {
                    whereQuery.Append(" and bp.branch_id in @BranchIds");
                    parameters.Add("@BranchIds", baseRequestDto.branch_ids);
                }

                var rawBookingCodes = await _dbConnection.QueryAsync<string>(PagingQuery + whereQuery.ToString()+ sortQuery + LimitQuery  , parameters);

                parameters.Add("@codes", rawBookingCodes.ToList());
                if (!rawBookingCodes.Any())
                {
                    return JsonSerializer.Serialize(new
                    {
                        meta = new
                        {
                            status_code = 0,
                            message = "No booking schedules found for the specified date range."
                        },
                        data = new List<object>()
                    });

                }
                
                string sql = // totalRecordsQuery + whereQuery.ToString() + ";" +
                    bookingScheduleQuery + whereQuery.ToString() + sortQuery +";"
                    +cteRevenueQuery +whereQuery.ToString()+ sortQuery + selectRevenueQuery + ";"
                    + cteRevenueQuery + whereQuery.ToString() + summaryRevenueQuery +";"
                    + memberEventQuerry ;
                List<dynamic> rawBookingSchedule;
                //List<LineListResDto> lineListResDto;
                List<dynamic> revenueList ;
                List<dynamic> memberEventRaw;
                dynamic summation;
                int recordsTotal;

                using (var multi = await _dbConnection.QueryMultipleAsync(sql, parameters))
                {
                    //recordsTotal = await multi.ReadSingleAsync<int>();
                    rawBookingSchedule = (await multi.ReadAsync()).ToList();
                    revenueList = (await multi.ReadAsync<dynamic>()).ToList();
                    summation = await multi.ReadSingleOrDefaultAsync<dynamic>();
                    memberEventRaw = (await multi.ReadAsync<dynamic>()).ToList();
                }


                int totalPages = (int)Math.Ceiling((double)summation.total_records / baseRequestDto.pageLimit);
                var links = PaginationLinkHelper.GeneratePaginationLinks(fullUrl, baseRequestDto, totalPages);

                var culture = new System.Globalization.CultureInfo("vi-VN");
                // test thay doi
                var grouped = rawBookingSchedule
                    .GroupBy(x => new { x.code })
                    .Select(g => new
                    {
                        booking_parent_id = g.Where(x => x.parent_id == null).FirstOrDefault()?.id,
                        code = g.Key.code,
                        member_name = g.Where(x => x.parent_id == null).FirstOrDefault()?.member_name,
                        start_date = g.FirstOrDefault()?.start_date,
                        end_date = g.FirstOrDefault()?.end_date,
                        status = g.Where(x => x.status != null).FirstOrDefault()?.status,
                        sub_type = g.FirstOrDefault()?.sub_type,
                        booking_type = g.FirstOrDefault()?.booking_type,
                        note = g.Where(x => x.parent_id == null).FirstOrDefault()?.note,
                        level = g.Where(x => x.parent_id == null).FirstOrDefault()?.level,
                        label = g.Where(x => x.parent_id == null).FirstOrDefault()?.label,
                        unit_price = g.Where(x => x.parent_id == null).FirstOrDefault()?.unit_price,
                        created_at = g.FirstOrDefault()?.created_at,
                        updated_at = g.FirstOrDefault()?.updated_at,
                        is_export = g.FirstOrDefault(x => x.member_id != null)?.is_export,
                        order_id = g.FirstOrDefault(x => x.member_id != null && x.parent_id == null)?.order_id,
                        is_cancel = g.Where(x => x.parent_id == null).FirstOrDefault()?.is_cancel,
                        branch_id = g.Where(x => x.parent_id == null).FirstOrDefault()?.branch_id,
                        member_events = memberEventRaw.Where(x => x.parent_id == g.FirstOrDefault(x => x.parent_id == null)?.id).Select(x => x.id).ToList(),
                        member_payment_booking = revenueList.FirstOrDefault(x => x.code == g.Key.code)?.member_payment??0, // khách trả tiền sân 
                        final_total_amount_booking = revenueList.FirstOrDefault(x => x.code == g.Key.code)?.final_total_amount??0, // tiền sân  mà khách cần trả
                        final_total = revenueList.FirstOrDefault(x => x.code == g.Key.code)?.total_amount ?? 0, // tiền sân và tiền dịch vụ cần trả 
                        member_debit = revenueList.FirstOrDefault(x => x.code == g.Key.code)?.member_debit ?? 0,// tiền khách nợ sân và dịch vụ
                        member_payment_service = revenueList.FirstOrDefault(x => x.code == g.Key.code)?.member_payment_service ?? 0,  // tiền dịch vụ khách trả
                        total_amount_service = revenueList.FirstOrDefault(x => x.code == g.Key.code)?.total_amount_service ?? 0, // tiền dịch vụ khách cần trả 1
                        total_payed = revenueList.FirstOrDefault(x => x.code == g.Key.code)?.member_paid ?? 0,// tiền khách đã trả sân và dịch vụ
                        detail = g
                            .Where(x => x.line_id != null)
                            .GroupBy(x => new { x.line_id, x.line, x.time_start, x.time_end })
                            .Select(gr =>
                            {
                                var dayOfWeeks = gr
                                    .Select(x =>
                                    {
                                        if (DateTime.TryParseExact(x.start_date, "dd-MM-yyyy", culture, DateTimeStyles.None, out DateTime d))
                                            return d.DayOfWeek.ToString(); // Monday, Tuesday, ...
                                        return null;
                                    })
                                    .Where(x => x != null)
                                    .Distinct()
                                    .ToList();

                                var startDates = gr
                                    .Select(x => DateTime.ParseExact(x.start_date, "dd-MM-yyyy", culture))
                                    .ToList();

                                var endDates = gr
                                    .Select(x => DateTime.ParseExact(x.end_date, "dd-MM-yyyy", culture))
                                    .ToList();

                                return new
                                {
                                    line_id = gr.Key.line_id,
                                    line = gr.Key.line,
                                    time_start = gr.Key.time_start,
                                    time_end = gr.Key.time_end,
                                    start_date = startDates.Min().ToString("dd-MM-yyyy"),
                                    end_date = endDates.Max().ToString("dd-MM-yyyy"),
                                    day_of_week = dayOfWeeks,
                                    booking_ids= gr.Select(x => new { id = x.id, start_date = x.start_date }).Distinct().ToList(),
                                    dates = gr.Select(x => x.start_date)
                                            .Distinct()
                                            .OrderBy(dateStr => DateTime.ParseExact(dateStr, "dd-MM-yyyy", culture))
                                            .ToList()
                                };
                            }).ToList()
                    })
                    .ToList();



                var result = new
                {
                    meta = new
                    {
                        metaResponse.status_code,
                        metaResponse.message,
                        pagination = new
                        {
                            total = summation.total_records,
                            count = grouped.Count(),
                            per_page = baseRequestDto.pageLimit,
                            total_pages = totalPages,
                            links
                        }
                    },
                    summary =  summation,
                    request = baseRequestDto,
                    data = grouped
                };
                return JsonSerializer.Serialize(result);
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
                    data = new List<object>()
                };

                return JsonSerializer.Serialize(errorResult);
            }
        }
    }
}
