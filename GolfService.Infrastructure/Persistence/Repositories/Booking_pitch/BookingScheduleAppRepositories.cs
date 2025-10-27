using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using AutoMapper;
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
using static MassTransit.ValidationResultExtensions;

namespace GolfService.Infrastructure.Persistence.Repositories.Booking_pitch
{
    public partial class BookingScheduleAppRepositories : IBookingScheduleAppRepositories
    {
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly IDbConnection _dbConnection;
        private readonly ILogger<BookingScheduleAppRepositories> _logger;
        public BookingScheduleAppRepositories(IDbConnection dbConnection, IHttpContextAccessor httpContext, ILogger<BookingScheduleAppRepositories> logger)
        {
            _dbConnection = dbConnection;
            _httpContextAccessor = httpContext;
            _logger = logger;
        }

        public async Task<string> AddMemberBookingScheduleEventAppAsync(BookingScheduleDto addMemberBookingScheduleEventDto, CancellationToken cancellation)
        {
            MetaRespones metaResponse = new MetaRespones();
            try
            {
                // Lấy giá trị header
                var header = GetValueHeader.GetData(_httpContextAccessor.HttpContext.Request);
                // Kiểm tra xem header có null hay không
                if (string.IsNullOrEmpty(header.TenantId) || string.IsNullOrEmpty(header.MemberId))
                {
                    bool isLocalhost = _httpContextAccessor.HttpContext.Request.Host.Host.Contains("localhost");
                    if (!isLocalhost)
                    {
                        metaResponse.status_code = 1;
                        metaResponse.message =
                            (string.IsNullOrEmpty(header.TenantId) ? "tenant_Id is required." : string.Empty) +
                            (string.IsNullOrEmpty(header.UserId) ? " user_Id is required." : string.Empty);

                        return JsonSerializer.Serialize(new
                        {

                            meta = metaResponse,
                            data = new List<object>()
                        });
                    }
                }
                else
                {
                    addMemberBookingScheduleEventDto.tenant_id = string.IsNullOrEmpty(header.TenantId) != true ? uint.Parse(header.TenantId) : null;
                    addMemberBookingScheduleEventDto.member_id = string.IsNullOrEmpty(header.MemberId) != true ? uint.Parse(header.MemberId) : null;
                }

                // thêm thành viên 
                //var listBookingScheduleEventDtos = await _dbConnection.QueryAsync("SELECT * FROM booking_pitches WHERE parent_id = @Id", new { Id = addMemberBookingScheduleEventDto.id });

                var listBookingScheduleDtos = await _dbConnection.QueryAsync("SELECT * FROM booking_pitches WHERE code = @code ", new { code = addMemberBookingScheduleEventDto.code });

                if (listBookingScheduleDtos == null || listBookingScheduleDtos.Count() == 0)
                {
                    metaResponse.status_code = 1;
                    metaResponse.message = "Không tìm thấy sự kiện đặt sân";
                    return JsonSerializer.Serialize(new { meta = metaResponse, data = new List<object>() });
                }


                var rawBookingScheduleEvent = listBookingScheduleDtos.FirstOrDefault(x => x.parent_id == null && x.id == addMemberBookingScheduleEventDto.id);

                int count = (int)listBookingScheduleDtos.Where(x => x.member_id != null && x.parent_id == addMemberBookingScheduleEventDto.id && x.is_cancel == 0).Sum(x => x.quantity_ticket);
                if (count >= (int)rawBookingScheduleEvent.quantity_ticket_max)
                {
                    metaResponse.status_code = 1;
                    metaResponse.message = "Số lượng thành viên đã đạt tối đa";
                    return JsonSerializer.Serialize(new { meta = metaResponse, data = new List<object>() });
                }
                //BookingScheduleDto rawBookingScheduleEvent = await _dbConnection.QueryFirstOrDefaultAsync<BookingScheduleDto>("SELECT * FROM booking_pitches WHERE id = @Id and parent_id is null", new { Id = addMemberBookingScheduleEventDto.id });


                addMemberBookingScheduleEventDto.detail = new List<VisualDayScheduleDetailDto>();

                // Tổng vé từ danh sách member_events mới thêm
                int newTickets = addMemberBookingScheduleEventDto.member_events
                    .Sum(m => m.quantity_ticket ?? 0);

                // So sánh với max
                if (count + newTickets > (int)rawBookingScheduleEvent.quantity_ticket_max)
                {
                    metaResponse.status_code = 1;
                    metaResponse.message = $"Số lượng vé đã có là {count}, số lượng vé mới là {newTickets}, đã vượt quá số lượng tối đa {(int)rawBookingScheduleEvent.quantity_ticket_max}";
                    return JsonSerializer.Serialize(new { meta = metaResponse, data = new List<object>() });
                }

                if (addMemberBookingScheduleEventDto.member_events != null && addMemberBookingScheduleEventDto.member_events.Count > 0)
                {
                    foreach (var member in addMemberBookingScheduleEventDto.member_events)
                    {
                        uint? memberId;
                        if (member.id == null) memberId = 46574u;
                        else memberId = member.id;
                        if (member.id != null && member.id != 0 && (member.discount_type == "string" || string.IsNullOrEmpty(member.discount_type)))
                        {
                            var DiscountQuery = @"select mr.discount_type, mr.discount, m.id , mr.id as rank_id  from members m 
                                        join membership_rank mr on mr.id = m.level 
                                        where m.`level`  is not null and m.id = @member_id";
                            var rawDiscount = await _dbConnection.QueryFirstOrDefaultAsync(DiscountQuery, new { member_id = member.id });
                            if (rawDiscount != null)
                            {
                                member.discount_type = rawDiscount.discount_type;
                                member.discount = rawDiscount.discount;
                            }
                        }

                        decimal? discount_unit_price = 0;
                        if (!string.IsNullOrEmpty(member.tel) && member.tel != "string")
                        {
                            if (!string.IsNullOrEmpty(member.discount_type) && member.discount_type != "string" && member.discount != null && member.discount > 0)
                            {
                                if (member.discount_type == "percent")
                                {
                                    discount_unit_price = (rawBookingScheduleEvent.unit_price * member.quantity_ticket * (decimal)member.discount / 100);
                                }
                                else if (member.discount_type == "fixed")
                                {
                                    discount_unit_price = (decimal)member.discount;
                                }
                            }
                        }

                        if (member.tax_id != null && member.tax_id > 0)
                        {
                            var taxQuery = @"select amount from tax_rates where id = @taxId";
                            var taxRate = await _dbConnection.QueryFirstOrDefaultAsync<decimal>(taxQuery, new { taxId = member.tax_id });

                            member.tax_amount = (rawBookingScheduleEvent.unit_price * member.quantity_ticket - discount_unit_price) * taxRate / 100;
                        }


                        // Thêm vào detail dù là đã có hay mới tạo
                        addMemberBookingScheduleEventDto.detail.Add(new VisualDayScheduleDetailDto()
                        {
                            member_id = memberId,
                            quantity_ticket = member.quantity_ticket,
                            unit_price = rawBookingScheduleEvent?.unit_price,
                            discount_type = !string.IsNullOrEmpty(member.tel) && member.tel != "string" ? member?.discount_type : "fixed",
                            discount = !string.IsNullOrEmpty(member.tel) && member.tel != "string" ? member.discount : 0,
                            final_total_amount = rawBookingScheduleEvent.unit_price * member.quantity_ticket - discount_unit_price,
                            time_start = null,
                            time_end = null,
                            //start_date = DateTime.Parse(rawBookingScheduleEvent.start_date).ToString("yyyy-MM-dd HH:mm:ss"),
                            //end_date = DateTime.Parse(rawBookingScheduleEvent.end_date).ToString("yyyy-MM-dd HH:mm:ss"),
                            start_date = rawBookingScheduleEvent.start_date?.ToString("yyyy-MM-dd HH:mm:ss"),
                            end_date = rawBookingScheduleEvent.end_date?.ToString("yyyy-MM-dd HH:mm:ss"),
                            member_payment = member.member_payment,
                            payment_type = member.payment_type,
                            payment_method = member.payment_method,
                            user_id = addMemberBookingScheduleEventDto.user_id != null && addMemberBookingScheduleEventDto.user_id != 0 ? addMemberBookingScheduleEventDto.user_id : rawBookingScheduleEvent.user_id,
                            employee_id = addMemberBookingScheduleEventDto.employee_id != null && addMemberBookingScheduleEventDto.employee_id != 0 ? addMemberBookingScheduleEventDto.employee_id : rawBookingScheduleEvent.employee_id,
                            branch_id = addMemberBookingScheduleEventDto.branch_id != null && addMemberBookingScheduleEventDto.branch_id != 0 ? addMemberBookingScheduleEventDto.branch_id : rawBookingScheduleEvent.branch_id,
                            tenant_id = addMemberBookingScheduleEventDto.tenant_id != null && addMemberBookingScheduleEventDto.tenant_id != 0 ? addMemberBookingScheduleEventDto.tenant_id : rawBookingScheduleEvent.tenant_id,
                            note = member.note,
                            is_app = 1,
                            payment_status_app = "unpaid",
                        });



                    }
                }

                //return JsonSerializer.Serialize(addMemberBookingScheduleEventDto);
                //  Bắt đầu giao dịch
                if (_dbConnection.State != ConnectionState.Open)
                {
                    _dbConnection.Open();
                }
                using (var transaction = _dbConnection.BeginTransaction())
                {
                    try
                    {
                        var sqlBuilder = new StringBuilder();
                        var parameters = new DynamicParameters();
                        if (addMemberBookingScheduleEventDto.detail != null && addMemberBookingScheduleEventDto.detail.Count > 0)
                        {
                            int i = 0;
                            foreach (var item in addMemberBookingScheduleEventDto.detail)
                            {

                                sqlBuilder.Append($@"INSERT INTO booking_pitches
                                        (code,parent_id, unit_price, time_start, time_end, max_hour,start_date,end_date,
                                         tenant_id,member_id,branch_id, employee_id, user_id,is_mon,is_tus, is_wed, is_thurs ,is_fri,is_sat,is_sun,
                                         is_month, is_day, is_event, is_cycle, is_fixed, booking_type,label,level, quantity_ticket, member_payment, final_total_amount,discount_type, discount, note, is_app, payment_status_app)
                                        VALUES
                                        (@code,@parent_id{i}, @unit_price{i}, @time_start{i}, @time_end{i}, @max_hour{i},@start_date{i},@end_date{i} ,
                                        @tenant_id{i},@member_id{i},@branch_id{i}, @employee_id{i}, @user_id{i},@is_mon{i},@is_tus{i},@is_wed{i},@is_thurs{i},@is_fri{i},@is_sat{i},@is_sun{i}, 
                                        @is_month{i}, @is_day{i},@is_event{i},@is_cycle{i},@is_fixed{i}, @booking_type{i},@label,@level,@quantity_ticket{i},
                                        @member_payment{i},@final_total_amount{i},@discount_type{i}, @discount{i}, @note{i} , @is_app{i}, @payment_status_app{i}); 

                                        SELECT LAST_INSERT_ID();");
                                //uint? quantity_tket_max = item.line_id != null && item.line_id!=0 ? (uint)bookingScheduleDto.quantity_ticket_max : null;
                                int? quantityTicketMax = (item.line_id != null && item.line_id != 0)
                                                          ? addMemberBookingScheduleEventDto.quantity_ticket_max : null;
                                parameters.Add("code", addMemberBookingScheduleEventDto.code);
                                parameters.Add($"parent_id{i}", addMemberBookingScheduleEventDto.id);
                                parameters.Add($"line_id{i}", item.line_id);
                                parameters.Add($"unit_price{i}", item.unit_price);
                                parameters.Add($"time_start{i}", item.time_start);
                                parameters.Add($"time_end{i}", item.time_end);
                                parameters.Add($"max_hour{i}", item.max_hour);
                                parameters.Add($"start_date{i}", item.start_date);
                                parameters.Add($"end_date{i}", item.end_date);
                                parameters.Add($"tenant_id{i}", item.tenant_id);
                                parameters.Add($"user_id{i}", item.user_id);
                                parameters.Add($"member_id{i}", item.member_id);
                                parameters.Add($"branch_id{i}", item.branch_id);
                                parameters.Add($"employee_id{i}", item.employee_id);
                                parameters.Add($"is_mon{i}", rawBookingScheduleEvent.is_mon);
                                parameters.Add($"is_tus{i}", rawBookingScheduleEvent.is_tus);
                                parameters.Add($"is_wed{i}", rawBookingScheduleEvent.is_wed);
                                parameters.Add($"is_thurs{i}", rawBookingScheduleEvent.is_thurs);
                                parameters.Add($"is_fri{i}", rawBookingScheduleEvent.is_fri);
                                parameters.Add($"is_sat{i}", rawBookingScheduleEvent.is_sat);
                                parameters.Add($"is_sun{i}", rawBookingScheduleEvent.is_sun);
                                parameters.Add($"is_day{i}", rawBookingScheduleEvent.is_day);
                                parameters.Add($"is_month{i}", rawBookingScheduleEvent.is_month);
                                parameters.Add($"is_event{i}", rawBookingScheduleEvent.is_event);
                                parameters.Add($"is_cycle{i}", rawBookingScheduleEvent.is_cycle);
                                parameters.Add($"is_fixed{i}", rawBookingScheduleEvent.is_fixed);
                                parameters.Add($"booking_type{i}", rawBookingScheduleEvent.booking_type);
                                parameters.Add($"quantity_ticket{i}", item.quantity_ticket);
                                parameters.Add($"label", rawBookingScheduleEvent.label);
                                parameters.Add($"level", rawBookingScheduleEvent.level);
                                parameters.Add($"member_payment{i}", item.member_payment);
                                parameters.Add($"final_total_amount{i}", item.final_total_amount);
                                parameters.Add($"discount_type{i}", item.discount_type);
                                parameters.Add($"discount{i}", item.discount);
                                parameters.Add($"note{i}", item.note ?? string.Empty);
                                parameters.Add($"is_app{i}", item.is_app ?? 0);
                                parameters.Add($"payment_status_app{i}", item.payment_status_app ?? "unpaid");

                                var newId = await _dbConnection.ExecuteScalarAsync<uint>(sqlBuilder.ToString(), parameters, transaction);

                                item.id = newId;
                                if (item.member_payment != null & item.member_payment != 0)
                                {
                                    // kiêmr tra xem có deposit hay không
                                    string checkSql = @"SELECT total_money FROM gym_incomes 
                                                    WHERE refer_id = @refer_id AND refer_type = 'booking_pitch' 
                                                    AND tenant_id = @tenant_id and total_money>0 and member_id=@member_id";
                                    var memberPaymentExists = await _dbConnection.ExecuteScalarAsync<decimal?>(checkSql, new
                                    {
                                        refer_id = rawBookingScheduleEvent.id,
                                        tenant_id = rawBookingScheduleEvent.tenant_id,
                                        member_id = item.member_id
                                    }, transaction);
                                    if (memberPaymentExists == null || item.final_total_amount > memberPaymentExists)
                                    {
                                        string insertDepositSql = @"INSERT INTO gym_incomes 
                                                    (code, order_date, refer_id, refer_type, payment_type,
                                                     total_money, payment_method, member_id, employee_id,
                                                     tenant_id, created_id, updated_id, branch_id, created_at, updated_at, payment_reason)
                                                    VALUES
                                                    (@code, @order_date, @refer_id, @refer_type, @payment_type,
                                                     @total_money, @payment_method, @member_id, @employee_id,
                                                     @tenant_id, @created_id,@updated_id, @branch_id, NOW(), NOW(),@payment_reason);
                                                     ";

                                        if (string.IsNullOrEmpty(item.payment_reason) || item.payment_reason == "string")
                                        {
                                            item.payment_reason = "Mua vé vào sự kiện đơn:  " + rawBookingScheduleEvent.code;
                                        }
                                        await _dbConnection.ExecuteAsync(insertDepositSql, new
                                        {
                                            code = CodeGenerator.GenerateCode(),
                                            order_date = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
                                            refer_id = rawBookingScheduleEvent.id,
                                            refer_type = "booking_pitch",
                                            payment_type = item.payment_type ?? "cash",
                                            total_money = item.member_payment,
                                            payment_method = item.payment_method ?? "debit",
                                            member_id = item.member_id,
                                            tenant_id = item.tenant_id,
                                            created_id = item.user_id,
                                            updated_id = item.user_id,
                                            employee_id = item.employee_id,
                                            branch_id = item.branch_id,
                                            payment_reason = item.payment_reason
                                        }, transaction);
                                    }


                                }
                                i++;
                            }
                            //await _dbConnection.ExecuteAsync(sqlBuilder.ToString(), parameters, transaction);


                            // Commit giao dịch nếu mọi thứ thành công
                            transaction.Commit();
                            _dbConnection.Close();
                            var result = new
                            {
                                meta = metaResponse,
                                data = addMemberBookingScheduleEventDto
                            };
                            return JsonSerializer.Serialize(result);
                        }
                    }
                    catch (Exception ex)
                    {
                        // Rollback giao dịch nếu có lỗi
                        transaction.Rollback();
                        _dbConnection.Close();
                        metaResponse.status_code = 1;
                        metaResponse.message = "Lỗi khi thực hiện giao dịch: " + ex.Message;
                        return JsonSerializer.Serialize(new
                        {
                            meta = metaResponse,
                            data = new List<object>()
                        });
                    }
                }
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
            throw new NotImplementedException();
        }

        public async Task<string> DetailDayBookingScheduleAppAsync(string code, uint? member_id, CancellationToken cancellation)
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
                        metaResponse.message =
                            (string.IsNullOrEmpty(header.TenantId) ? "tenant_Id is required." : "") +
                            (string.IsNullOrEmpty(header.UserId) ? " user_Id is required." : "");

                        return JsonSerializer.Serialize(new
                        {
                            meta = metaResponse,
                            data = new object()
                        });
                    }
                }
                else
                {
                    member_id = string.IsNullOrEmpty(header.MemberId) != true ? uint.Parse(header.MemberId) : 46574u; // <-- add 'u'
                }
                uint user_id = string.IsNullOrEmpty(header.UserId) == true ? (uint)21 : uint.Parse(header.UserId);
                await CancelBookingScheduleApp.Execute(_dbConnection, code: code, UserId: user_id);
                if (member_id == null) member_id = 46574u; // <-- add 'u'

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
                                                join booking_pitches bp  on (bp.id = t.refer_id and t.refer_type ='App\\Models\\Booking\\BookingPitch' ) or (t.id = bp.transaction_id ) and bp.code = @code  and t.tenant_id =@TenantId 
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
                                                bp.is_cancel, bp.is_discount_area,  bp.transfer_id, s.paid as member_service_paid
                                                from booking_pitches bp 
                                                left join line_list ll on  ll.id = bp.line_id
                                                left join members m on m.id = bp.member_id
                                                left join service_payments  s on s.booking_pitch_id = bp.id
                                                left join users u on u.id = bp.user_id
                                                left join booking_pitch_prices  bpp on bpp.category_id  = ll.category_id
                                                left join booking_payments bpay on bp.id = bpay.refer_id
                                                WHERE  bp.tenant_id = @TenantId  
                                                and bp.code = @code and bp.member_id = @member_id  order by bp.id";

                string serviceQuery = @" select bp.id  as booking_pitch_id, bp.code ,tsl.id as transaction_sell_line_id, tsl.product_id, p.name, tsl.unit_price, u.actual_name, tsl.quantity, 
                                        tsl.f_convert, tsl.id_sort, tsl.line_discount_amount,tsl.line_discount_type,
                                        tsl.sell_line_note , tsl.variation_id, tsl.tax_id, tsl.item_tax  as tax_amount, t.final_total  , t.payment_status, t.id as transaction_id 
                                        from transactions t 
                                        join booking_pitches bp  on ((bp.id = t.refer_id and t.refer_type ='App\\Models\\Booking\\BookingPitch' ) or (t.id = bp.transaction_id ))
                                        and bp.code = @code  and t.tenant_id =@TenantId 
                                        join transaction_sell_lines tsl on tsl.transaction_id  = t.id   
                                        join products p on p.id = tsl.product_id
                                        join units u on u.id = p.unit_id 
                                        where bp.code = @code ";

                var parameters = new DynamicParameters();
                parameters.Add("@code", code);
                parameters.Add("@TenantId", string.IsNullOrEmpty(header.TenantId) == true ? 1 : header.TenantId);
                parameters.Add("@member_id", member_id);

                List<DetailBookingScheduleResDto> rawDetailBookingSchedule;
                List<ServiceAppResDto> serviceList;
                using (var multi = await _dbConnection.QueryMultipleAsync(DetailBookingScheduleQuery + ";" + serviceQuery, parameters))
                {
                    rawDetailBookingSchedule = (await multi.ReadAsync<DetailBookingScheduleResDto>()).ToList();
                    serviceList = (await multi.ReadAsync<ServiceAppResDto>()).ToList();
                }


                var culture = new System.Globalization.CultureInfo("vi-VN");
                var grouped = rawDetailBookingSchedule
                    .GroupBy(x => new { x.code })
                    .Select(g => new
                    {
                        booking_parent_id = g.FirstOrDefault()?.id,
                        code = g.Key.code,
                        member_name = g.FirstOrDefault()?.member_name,
                        member_id = g.FirstOrDefault()?.member_id,
                        member_code = g.FirstOrDefault()?.member_code,
                        tel = g.FirstOrDefault()?.tel,
                        start_date = g.FirstOrDefault()?.start_date,
                        end_date = g.FirstOrDefault()?.end_date,
                        status = g.Where(x => x.parent_id == null).FirstOrDefault()?.status,
                        sub_type = g.FirstOrDefault()?.sub_type,
                        booking_type = g.FirstOrDefault()?.booking_type,
                        member_payment = g.Where(x => x.parent_id == null).FirstOrDefault()?.member_payment,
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
                        member_service_paid = g.Where(x => x.parent_id == null).FirstOrDefault()?.member_service_paid,
                        transaction_id = g.Where(x => x.parent_id == null).FirstOrDefault()?.transaction_id,
                        customer_due_amount = g.Where(x => x.parent_id == null).FirstOrDefault()?.customer_due_amount,
                        final_total_amount = g.Where(x => x.parent_id == null).FirstOrDefault()?.final_total_amount,
                        total_amount = g.FirstOrDefault()?.total_amount,
                        created_at = g.FirstOrDefault()?.created_at,
                        updated_at = g.FirstOrDefault()?.updated_at,
                        is_mon = g.FirstOrDefault()?.is_mon,
                        is_tus = g.FirstOrDefault()?.is_tus,
                        is_wed = g.FirstOrDefault()?.is_wed,
                        is_thurs = g.FirstOrDefault()?.is_thurs,
                        is_fri = g.FirstOrDefault()?.is_fri,
                        is_sat = g.FirstOrDefault()?.is_sat,
                        is_sun = g.FirstOrDefault()?.is_sun,
                        event_info = new
                        {
                            quantity_ticket_max = g.FirstOrDefault()?.quantity_ticket_max,
                            quantity_ticket_min = g.FirstOrDefault()?.quantity_ticket_min,
                            revenue_max = g.FirstOrDefault()?.revenue_max,
                            level = g.FirstOrDefault()?.level,
                            label = g.FirstOrDefault()?.label,
                            unit_price = g.FirstOrDefault()?.unit_price,
                        },
                        member_events = g.Where(x => x.member_id != null && x.booking_type == "event_booking").Select(s => new
                        {
                            s.id,
                            s.member_id,
                            s.member_code,
                            s.member_name,
                            s.tel,
                            s.unit_price,
                            s.quantity_ticket,
                            total_paid_amount = s.member_payment, //s.unit_price * s.quantity_ticket,
                            final_total_amount = s.final_total_amount,
                            s.is_cancel,
                            s.status,
                        }).ToList(),
                        detail = g
                            .Where(x => x.line_id != null)
                            .GroupBy(x => new { x.line_id, x.line, x.time_start, x.time_end, x.max_hour, x.category_id, x.total_amount })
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
                                    category_id = gr.Key.category_id,
                                    time_start = gr.Key.time_start,
                                    time_end = gr.Key.time_end,
                                    max_hour = gr.Key.max_hour,
                                    total_amount = gr.Key.total_amount,
                                    start_date = startDates.Min().ToString("dd-MM-yyyy"),
                                    end_date = endDates.Max().ToString("dd-MM-yyyy"),
                                    day_of_week = dayOfWeeks,
                                    booking_ids = gr.Select(x => new { id = x.id, start_date = x.start_date, x.is_cancel, x.transfer_id }).Distinct().ToList(),
                                    dates = gr.Select(x => x.start_date)
                                            .Distinct()
                                            .OrderBy(dateStr => DateTime.ParseExact(dateStr, "dd-MM-yyyy", culture))
                                            .ToList()
                                };
                            }).ToList()
                    })
                    .ToList();
                var groupedServiceList = serviceList
                .GroupBy(s => new { s.booking_pitch_id, s.code, s.transaction_id, s.final_total, s.payment_status })
                .Select(g => new
                {
                    booking_pitch_id = g.Key.booking_pitch_id,
                    code = g.Key.code,
                    transaction_id = g.Key.transaction_id,
                    final_total = g.Key.final_total,
                    payment_status = g.Key.payment_status,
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
                    data = grouped.FirstOrDefault(),
                    services = groupedServiceList.FirstOrDefault() ?? new object()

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
            throw new NotImplementedException();
        }

        public async Task<string> GetMembershipRankAppAsync(uint? member_id, CancellationToken cancellation)
        {
            MetaRespones metaResponse = new MetaRespones();
            try
            {
                uint tenant_id = 1;
                // Lấy giá trị header
                var header = GetValueHeader.GetData(_httpContextAccessor.HttpContext.Request);
                // Kiểm tra xem header có null hay không
                if (string.IsNullOrEmpty(header.TenantId) || string.IsNullOrEmpty(header.UserId))
                {
                    bool isLocalhost = _httpContextAccessor.HttpContext.Request.Host.Host.Contains("localhost");
                    if (!isLocalhost)
                    {
                        metaResponse.status_code = 1;
                        metaResponse.message =
                            (string.IsNullOrEmpty(header.TenantId) ? "tenant_Id is required." : "") +
                            (string.IsNullOrEmpty(header.UserId) ? " user_Id is required." : "");

                        return JsonSerializer.Serialize(new
                        {
                            meta = metaResponse,
                            data = new object()
                        });
                    }
                }
                else
                {
                    member_id = string.IsNullOrEmpty(header.MemberId) != true ? uint.Parse(header.MemberId) : 46574u; // <-- add 'u'
                    tenant_id = string.IsNullOrEmpty(header.TenantId) != true ? uint.Parse(header.TenantId) : 1u;
                }

                string selectMembershipRankApp = @"select mr.id , mr.name ,mr.min_amount, mr.max_amount,
                                            mr.discount, mr.discount_type, mr.description, mr.is_active,
                                            mr.tenant_id, mr.branch_id, m.id as member_id, concat(m.first_name ,' ',m.last_name ) 
                                            from membership_rank mr 
                                            join members m on m.`level` = mr.id 
                                            where mr.tenant_id = @tenant_id and mr.is_active = 1  and m.id=@MemberId ";
                var parameters = new DynamicParameters();
                parameters.Add("@MemberId", member_id);
                parameters.Add("@tenant_id", tenant_id);

                var membershipRankAppRaw = await _dbConnection.QueryFirstOrDefaultAsync(selectMembershipRankApp, parameters);


                return JsonSerializer.Serialize(new
                {
                    meta = metaResponse,
                    data = membershipRankAppRaw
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
                    data = new List<object>()
                };

                return JsonSerializer.Serialize(errorResult);
            }
            throw new NotImplementedException();
        }

        public async Task<string> ListDayBookingScheduleAppAsync(BookingScheduleFilterDto baseRequestDto, CancellationToken cancellation)
        {
            MetaRespones metaResponse = new MetaRespones();
            try
            {

                // Lấy giá trị header
                var header = GetValueHeader.GetData(_httpContextAccessor.HttpContext.Request);
                // Kiểm tra xem header có null hay không
                if (string.IsNullOrEmpty(header.TenantId) || string.IsNullOrEmpty(header.MemberId))
                {
                    bool isLocalhost = _httpContextAccessor.HttpContext.Request.Host.Host.Contains("localhost");
                    if (!isLocalhost)
                    {
                        metaResponse.status_code = 1;

                        metaResponse.message = (string.IsNullOrEmpty(header.TenantId) == true ? "tenant_Id is required." : "" )+
                                               (string.IsNullOrEmpty(header.MemberId) == true ? " member_Id is required." : "");

                        return JsonSerializer.Serialize(new
                        {

                            meta = metaResponse,
                            request =baseRequestDto,
                            data = new List<object>()
                        });
                    }
                }
                else
                {
                    baseRequestDto.tenant_id = string.IsNullOrEmpty(header.TenantId) != true ? int.Parse(header.TenantId) : null;
                    baseRequestDto.member_ids = string.IsNullOrEmpty(header.MemberId) != true ? new List<uint> { uint.Parse(header.MemberId) } : new List<uint> { 46574u }; // Mặc định là 46574 nếu không có member_id

                }
                uint user_id = string.IsNullOrEmpty(header.UserId) == true ? (uint)21 : uint.Parse(header.UserId);
                await CancelBookingScheduleApp.Execute(_dbConnection, baseRequestDto.fromDate, baseRequestDto.toDate, " and bp.created_at >= @StartDate  and bp.created_at <= @EndDate", UserId: user_id);

                // xu ly du lieu
                var request = _httpContextAccessor.HttpContext.Request;
                string fullUrl = $"{request.Scheme}://{request.Host}{request.Path}";

                int offset = (baseRequestDto.page - 1) * baseRequestDto.pageLimit;

                string PagingQuery = @"select DISTINCT  (bp.code)  from booking_pitches bp 
                                    WHERE bp.tenant_id = @TenantId 
                                    and (bp.parent_id is null or bp.is_event =1) and bp.member_id is not null
                                    and bp.member_id in @member_ids  ";

                string LimitQuery = @" LIMIT @pageSize OFFSET @offset";

                string totalRecordsQuery = @"select count(DISTINCT bp.code) from booking_pitches bp 
                                            WHERE  bp.tenant_id = @TenantId and (bp.parent_id is null or bp.is_event =1) and bp.member_id is not null
                                            and bp.member_id in @member_ids";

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
                                                join booking_pitches bp on ((bp.id = t.refer_id and t.refer_type ='App\\Models\\Booking\\BookingPitch' ) or (t.id = bp.transaction_id )) 
                                                and bp.code in @codes  and t.tenant_id =@TenantId 
                                                group by t.id ) ,
                                                 booking_payments as ( select gi.member_id , gi.refer_id , sum(gi.total_money) as member_payment  from gym_incomes  gi 
                                                join booking_pitches bp on bp.id = gi.refer_id and gi.refer_type ='booking_pitch' and bp.code in @codes 
                                                and gi.tenant_id  = @TenantId GROUP BY gi.member_id , gi.refer_id )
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
	                                                	 		and COALESCE(s.service_amount,0) = COALESCE(s.final_total,0) and s.booking_pitch_id  is not null then 'paid'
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
                                                and bp.code in @codes ";
                string sortQuery = "  order by bp.updated_at desc , bp.id asc";

                string cteRevenueQuery = @"with sell_orders as (
                                        select t.id as transaction_id ,t.invoice_no, t.refer_id  , t.sub_type , 
                                        COALESCE(sum(case
           	                                        when tp.payment_type = 'in_come' then tp.amount
           	                                        else 0 - tp.amount
                                                end),0) as amount, tp.payment_type, t.final_total , bp.id as booking_pitch_id
                                        from transaction_payments tp
                                        right join transactions t on t.id = tp.transaction_id 
                                        right join booking_pitches bp on ((bp.id = t.refer_id and t.refer_type ='App\\Models\\Booking\\BookingPitch' ) or (t.id = bp.transaction_id )) and bp.code in @codes  and t.tenant_id =@TenantId 
                                        group by t.id
                                    ),
                                    booking_payments as ( select gi.member_id , gi.refer_id , sum(gi.total_money) as member_payment  from gym_incomes  gi 
                                    join booking_pitches bp on bp.id = gi.refer_id and gi.refer_type ='booking_pitch' and bp.code in @codes 
                                    and gi.tenant_id  = @TenantId  GROUP BY gi.member_id , gi.refer_id )
                                    ,revenue as(select bp.id as booking_id, bp.code , bpay.member_payment,
                                    bp.final_total_amount,  so.transaction_id , COALESCE(so.amount,0) as member_payment_service,
                                    COALESCE(so.final_total,0) as total_amount_service , bp.final_total_amount + COALESCE(so.final_total,0) as total_amount,
                                    COALESCE(so.amount,0)+ COALESCE(bpay.member_payment,0) as member_paid , 
                                    bp.final_total_amount + COALESCE(so.final_total,0) - (COALESCE(so.amount,0)+ COALESCE(bpay.member_payment,0)) as member_debit
                                    from booking_pitches bp  
                                    left join sell_orders so on so.booking_pitch_id = bp.id 
                                    left join booking_payments bpay on bp.id = bpay.refer_id 
                                      where bp.parent_id is null and bp.order_id is null ";

                string selectRevenueQuery = @" ) select * from revenue where code in @codes ";

                string summaryRevenueQuery = @" ) select count(bp.code) as total_records, 
                                                sum(member_payment_service) as total_member_payment_service, sum(total_amount_service) as total_amount_service,
                                                sum(total_amount) as total_amount, sum(member_debit) as total_member_debit from revenue bp ";


                var whereQuery = new StringBuilder("");
                if (!string.IsNullOrEmpty(baseRequestDto.fromDate) && !string.IsNullOrEmpty(baseRequestDto.toDate))
                {
                    whereQuery.Append(" and bp.created_at >= @StartDate  and bp.created_at <= @EndDate ");
                }
                if (baseRequestDto.is_day && !baseRequestDto.is_fixed && !baseRequestDto.is_event)
                {
                    whereQuery.Append(" and bp.is_day = 1 ");
                }
                if (baseRequestDto.is_fixed && !baseRequestDto.is_day && !baseRequestDto.is_event)
                {
                    whereQuery.Append(" and bp.is_fixed = 1 ");
                }
                if (baseRequestDto.is_event && !baseRequestDto.is_day && !baseRequestDto.is_fixed)
                {
                    whereQuery.Append(" and bp.is_event = 1 ");
                }
                

                var parameters = new DynamicParameters();
                parameters.Add("@StartDate", $"{baseRequestDto.fromDate} 00:00:00");
                parameters.Add("@EndDate", $"{baseRequestDto.toDate} 23:59:59");
                parameters.Add("@TenantId", string.IsNullOrEmpty(header.TenantId) == true ? 1 : header.TenantId); // Giả sử tenant_id là 1, có thể thay đổi theo yêu cầu
                parameters.Add("@pageSize", baseRequestDto.pageLimit);
                parameters.Add("@offset", offset);
                if (baseRequestDto.member_ids == null || baseRequestDto.member_ids.Count == 0)
                {
                    baseRequestDto.member_ids = new List<uint> { 1492817 }; // Nếu không có member_ids thì mặc định là 0
                }
                if (baseRequestDto.member_ids != null && baseRequestDto.member_ids.Count > 0)
                {
                    whereQuery.Append(" and bp.member_id in @member_ids ");
                    parameters.Add("@member_ids", baseRequestDto.member_ids);
                }
                
                var rawBookingCodes = await _dbConnection.QueryAsync<string>(PagingQuery + whereQuery.ToString() + sortQuery + LimitQuery, parameters);

                parameters.Add("@codes", rawBookingCodes.ToList());
                if (!rawBookingCodes.Any())
                {
                    return JsonSerializer.Serialize(new
                    {
                        meta = new
                        {
                            status_code = 0,
                            message = "No booking schedules found for the specified date range.",
                            request = baseRequestDto
                        },
                        data = new List<object>()
                    });

                }
                string sql =// totalRecordsQuery + whereQuery.ToString() + ";" + 
                    bookingScheduleQuery + whereQuery.ToString() + sortQuery +
                    ";" + cteRevenueQuery + whereQuery.ToString() + sortQuery + selectRevenueQuery + ";" + cteRevenueQuery + whereQuery.ToString() + summaryRevenueQuery;
                List<dynamic> rawBookingSchedule;
                List<dynamic> revenueList;
                dynamic summation;
                //List<LineListResDto> lineListResDto;
                int recordsTotal;
                using (var multi = await _dbConnection.QueryMultipleAsync(sql, parameters))
                {
                    //recordsTotal = await multi.ReadSingleAsync<int>();
                    rawBookingSchedule = (await multi.ReadAsync()).ToList();
                    //lineListResDto = (await multi.ReadAsync<LineListResDto>()).ToList();
                    revenueList = (await multi.ReadAsync<dynamic>()).ToList();
                    summation = await multi.ReadSingleOrDefaultAsync<dynamic>();
                }


                int totalPages = (int)Math.Ceiling((double)summation.total_records / baseRequestDto.pageLimit);
                var links = PaginationLinkHelper.GeneratePaginationLinks(fullUrl, baseRequestDto, totalPages);

                var culture = new System.Globalization.CultureInfo("vi-VN");

                var grouped = rawBookingSchedule
                    .GroupBy(x => new
                    {
                        x.code,
                        x.member_name,
                        // Nếu booking_type = event_booking thì đưa booking_type vào key để không nhóm chung
                        specialKey = x.booking_type == "event_booking" ? x.id : null
                    })
                    .Select(g => new
                    {
                        booking_parent_id = g.FirstOrDefault()?.id,
                        code = g.Key.code,
                        member_name = g.Key.member_name,
                        member_id = g.Where(x => x.status != null).FirstOrDefault()?.member_id ,
                        start_date = g.FirstOrDefault()?.start_date,
                        end_date = g.FirstOrDefault()?.end_date,
                        status = g.Where(x => x.status != null).FirstOrDefault()?.status,
                        sub_type = g.FirstOrDefault()?.sub_type,
                        booking_type = g.FirstOrDefault()?.booking_type,
                        note = g.Where(x => x.parent_id == null).FirstOrDefault()?.note,
                        level = g.Where(x => x.parent_id == null).FirstOrDefault()?.level,
                        label = g.Where(x => x.parent_id == null).FirstOrDefault()?.label,
                        unit_price = g.Where(x => x.parent_id == null).FirstOrDefault()?.unit_price,
                        is_cancel = g.FirstOrDefault()?.is_cancel,
                        branch_id = g.Where(x => x.parent_id == null).FirstOrDefault()?.branch_id,
                        created_at = g.FirstOrDefault()?.created_at,
                        updated_at = g.FirstOrDefault()?.updated_at,
                        member_payment = revenueList.FirstOrDefault(x => x.code == g.Key.code)?.member_payment, // khách trả tiền sân
                        final_total_amount = revenueList.FirstOrDefault(x => x.code == g.Key.code)?.final_total_amount, // tiền sân  mà khách cần trả
                        total_amount = revenueList.FirstOrDefault(x => x.code == g.Key.code)?.total_amount, // tiền sân và tiền dịch vụ cần trả 
                        member_debit = revenueList.FirstOrDefault(x => x.code == g.Key.code)?.member_debit,// tiền khách nợ sân và dịch vụ
                        member_payment_service = revenueList.FirstOrDefault(x => x.code == g.Key.code)?.member_payment_service, // tiền dịch vụ khách trả
                        total_amount_service = revenueList.FirstOrDefault(x => x.code == g.Key.code)?.total_amount_service, // tiền dịch vụ khách cần trả 
                        member_paid = revenueList.FirstOrDefault(x => x.code == g.Key.code)?.member_paid,// tiền khách đã trả sân và dịch vụ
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
                                    booking_ids = gr.Select(x => new { id = x.id, start_date = x.start_date }).Distinct().ToList(),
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
                    summary = summation,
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
                    request = baseRequestDto,
                    data = new List<object>()
                };

                return JsonSerializer.Serialize(errorResult);
            }
            throw new NotImplementedException();
        }

        public async Task<string> RequestVerifyPaymentAppAsync(VerifyPaymentAppReqDto verifyPaymentAppReqDto, CancellationToken cancellation)
        {
            MetaRespones metaResponse = new MetaRespones();
            try
            {
                // Lấy giá trị header
                var header = GetValueHeader.GetData(_httpContextAccessor.HttpContext.Request);
                // Kiểm tra xem header có null hay không
                if (string.IsNullOrEmpty(header.TenantId) || string.IsNullOrEmpty(header.MemberId))
                {
                    bool isLocalhost = _httpContextAccessor.HttpContext.Request.Host.Host.Contains("localhost");
                    if (!isLocalhost)
                    {
                        metaResponse.status_code = 1;
                        metaResponse.message =
                            (string.IsNullOrEmpty(header.TenantId) ? "tenant_Id is required." : string.Empty) +
                            (string.IsNullOrEmpty(header.UserId) ? " user_Id is required." : string.Empty);

                        return JsonSerializer.Serialize(new
                        {

                            meta = metaResponse,
                            data = new List<object>()
                        });
                    }
                }
                else
                {
                    verifyPaymentAppReqDto.tenant_id = string.IsNullOrEmpty(header.TenantId) != true ? uint.Parse(header.TenantId) : null;
                    verifyPaymentAppReqDto.member_id = string.IsNullOrEmpty(header.MemberId) != true ? uint.Parse(header.MemberId) : null; // Mặc định là 46574 nếu không có member_id

                }
                // xu ly du lieu
                string updateBookingScheduleSql = @"UPDATE booking_pitches 
                                                SET transfer_proof_image = @transfer_proof_image, payment_status_app = 'pending' , updated_at = NOW() 
                                                WHERE code = @code AND member_id = @member_id AND tenant_id = @tenant_id AND id = @id or (parent_id= @id and booking_type <>'event_booking') ;";
                var parameters = new DynamicParameters();
                parameters.Add("@transfer_proof_image", verifyPaymentAppReqDto.transfer_proof_image);
                parameters.Add("@code", verifyPaymentAppReqDto.code);
                parameters.Add("@member_id", verifyPaymentAppReqDto.member_id);
                parameters.Add("@tenant_id", verifyPaymentAppReqDto.tenant_id);
                parameters.Add("@id", verifyPaymentAppReqDto.booking_parent_id);

                var rowsAffected = await _dbConnection.ExecuteAsync(updateBookingScheduleSql, parameters);
                if (rowsAffected == 0)
                {
                    metaResponse.status_code = 1;
                    metaResponse.message = "Không tìm thấy lịch đặt có mã: " + verifyPaymentAppReqDto.code;
                    return JsonSerializer.Serialize(new
                    {
                        meta = metaResponse,
                        data = new List<object>()
                    });
                }
                var result = new
                {
                    meta = metaResponse,
                    data = verifyPaymentAppReqDto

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
            throw new NotImplementedException();
        }


        public async Task<string> VisualDayBookingScheduleAppAsync(BookingScheduleDto visualDayScheduleDto, CancellationToken cancellation)
        {
            MetaRespones metaResponse = new MetaRespones();
            try
            {
                // Lấy giá trị header
                var header = GetValueHeader.GetData(_httpContextAccessor.HttpContext.Request);
                // Kiểm tra xem header có null hay không
                if (string.IsNullOrEmpty(header.TenantId) || string.IsNullOrEmpty(header.MemberId))
                {
                    bool isLocalhost = _httpContextAccessor.HttpContext.Request.Host.Host.Contains("localhost");
                    if (!isLocalhost)
                    {
                        metaResponse.status_code = 1;
                        metaResponse.message =
                            (string.IsNullOrEmpty(header.TenantId) ? "tenant_Id is required." : string.Empty) +
                            (string.IsNullOrEmpty(header.UserId) ? " user_Id is required." : string.Empty);

                        return JsonSerializer.Serialize(new
                        {

                            meta = metaResponse,
                            data = new List<object>()
                        });
                    }
                }
                else
                {
                    visualDayScheduleDto.tenant_id = string.IsNullOrEmpty(header.TenantId) != true ? uint.Parse(header.TenantId) : null;
                    visualDayScheduleDto.member_id = string.IsNullOrEmpty(header.MemberId) != true ? uint.Parse(header.MemberId) : null;
                }


                // xu ly du lieu

                visualDayScheduleDto.user_id = null;

                if (!string.IsNullOrEmpty(visualDayScheduleDto.start_date) && visualDayScheduleDto.start_date != "string")
                {
                    visualDayScheduleDto.start_date += " 00:00:00";
                }

                if (!string.IsNullOrEmpty(visualDayScheduleDto.end_date) && visualDayScheduleDto.end_date != "string")
                {
                    visualDayScheduleDto.end_date += " 23:59:59";
                }

                if (string.IsNullOrEmpty(visualDayScheduleDto.start_date) || visualDayScheduleDto.start_date == "string")
                {
                    visualDayScheduleDto.start_date = DateTime.Today.ToString("yyyy-MM-dd") + " 00:00:00";
                }

                if (string.IsNullOrEmpty(visualDayScheduleDto.end_date) || visualDayScheduleDto.end_date == "string")
                {
                    visualDayScheduleDto.end_date = DateTime.Today.ToString("yyyy-MM-dd") + " 23:59:59";
                }
                visualDayScheduleDto.is_day = 1;
                visualDayScheduleDto.booking_type = "visual_day_booking";
                visualDayScheduleDto.is_app = 1;
                visualDayScheduleDto.payment_status_app = "unpaid";
                DateTimeHelper.GetDayOfWeek(visualDayScheduleDto);

                // kiem tra ngay xem co bi trung hay khong
                var checkConflict = await CheckConflictDayBooking.CheckAsync(visualDayScheduleDto, _dbConnection);
                if (checkConflict != "ok")
                {
                    return checkConflict;
                }
                // tinh toan gia tien
                var (resultDto, errorMessage) = await BookingPriceCalculator.CalculateAsync(visualDayScheduleDto, _dbConnection);
                if (resultDto != null)
                {
                    //if (resultDto.member_id == null && !string.IsNullOrEmpty(resultDto.member_name))
                    //{
                    //    var memberId = await SaveNewMember.SaveNewMemberAsync(resultDto, _dbConnection);
                    //    if (memberId != null) resultDto.member_id = memberId;
                    //    else
                    //    {
                    //        metaResponse.status_code = 1;
                    //        metaResponse.message = "Không thể lưu khách hàng mới";
                    //        return JsonSerializer.Serialize(new { meta = metaResponse, data = new List<object>() });
                    //    }

                    //}


                    if (resultDto.member_id == null)
                    {
                        resultDto.member_id = 46574u; // <-- add 'u'
                    }

                    var result = await SaveBookingSchedulePitch.SaveScheduleAsync(resultDto, _dbConnection);
                    return result;
                }
                return errorMessage;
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
            throw new NotImplementedException();
        }
    }
}
