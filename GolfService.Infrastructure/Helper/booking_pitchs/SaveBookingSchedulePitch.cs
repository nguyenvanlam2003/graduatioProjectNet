using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using Dapper;
using GolfService.Application.Common.Dtos.Booking_pitch.RequestDto;
using GolfService.Application.Common.Dtos.Product;
using GolfService.Infrastructure.Helper.Common;
using GolfService.Share.SeeWork;
using GolfService.Application.Common.Interfaces.Notifications;
using GolfService.Infrastructure.Notifications;
using Microsoft.Extensions.Configuration;

namespace GolfService.Infrastructure.Helper.booking_pitchs
{
    public static class SaveBookingSchedulePitch
    {
        public static async Task<string> SaveScheduleAsync(BookingScheduleDto bookingScheduleDto, IDbConnection _dbConnection)
        {
            MetaRespones metaResponse = new MetaRespones();


            if (string.IsNullOrEmpty(bookingScheduleDto.code) || bookingScheduleDto.code == "string")
            {
                bookingScheduleDto.code = CodeGenerator.GenerateCode();
            }
            

            // Bắt đầu giao dịch
            if (_dbConnection.State != ConnectionState.Open)
            {
                _dbConnection.Open();
            }
            using (var transaction = _dbConnection.BeginTransaction())
            {
                try
                {
                    // kiểm tra có order_id không?  nếu có  sẽ không có phiếu thu và doanh thu của tiền sân 
                    if(bookingScheduleDto.order_id != null && bookingScheduleDto.order_id != 0)
                    {
                        // kiểm tra xem có tồn tại order_id không
                        string checkOrderSql = @"select o.id, o.number_rehearsal, o.number_rehearsal_used, o.table_price_id from orders o
                                                 left join tableprices t  on t.id = o.table_price_id
                                                 where t.is_hour_rehearsal = 1 and o.id = @order_id";
                        
                        var orderExists = await _dbConnection.QueryFirstOrDefaultAsync(checkOrderSql, new
                        {
                            order_id = bookingScheduleDto.order_id,
                        }, transaction);

                        if (orderExists == null || orderExists.Count<=0)
                        {
                            metaResponse.status_code = 1;
                            metaResponse.message = "Hợp đồng không tồn tại.";
                            return JsonSerializer.Serialize(new
                            {
                                meta = metaResponse,
                                data = new List<object>()
                            });
                        }

                        // kiểm tra xem số giờ tập đã sử dụng có vượt quá số giờ tập không
                        if (orderExists.number_rehearsal_used >= orderExists.number_rehearsal)
                        {
                            metaResponse.status_code = 1;
                            metaResponse.message = "Số buổi tập đã sử dụng vượt quá số buổi tập trong hợp đồng.";
                            return JsonSerializer.Serialize(new
                            {
                                meta = metaResponse,
                                data = new List<object>()
                            });
                        }

                        // kiểm tra số giờ đã sử dụng và số giờ đăng ký mới có vượt quá số giờ tập không
                        double newRehearsalHours = 0;
                        double oldRehearsalHours = 0;
                        if (bookingScheduleDto.id != null && bookingScheduleDto.id != 0)
                        {
                            oldRehearsalHours = await _dbConnection.QueryFirstOrDefaultAsync<double>(@"select COALESCE(sum(bp.max_hour), 0) as total_hour from booking_pitches bp
                                                              where bp.code =@code and bp.parent_id  is not null group by bp.code", new { code = bookingScheduleDto.code }, transaction);
                        }
                        foreach (var item in bookingScheduleDto.detail)
                        {
                            if (item.max_hour != null && item.max_hour > 0)
                            {
                                newRehearsalHours += (double)item.max_hour.Value;
                            }
                        }
                        if (newRehearsalHours + orderExists.number_rehearsal_used - oldRehearsalHours > orderExists.number_rehearsal)
                        {
                            metaResponse.status_code = 1;
                            metaResponse.message = "Số giờ đăng ký mới vượt quá số giờ tập trong hợp đồng.";
                            return JsonSerializer.Serialize(new
                            {
                                meta = metaResponse,
                                data = new List<object>()
                            });
                        }

                        // cập nhật số giờ đã sử dụng trong hợp đồng
                        string updateOrderSql = @"UPDATE orders 
                                                SET number_rehearsal_used = number_rehearsal_used + @newRehearsalHours - @oldRehearsalHours
                                                WHERE id = @order_id";
                        await _dbConnection.ExecuteAsync(updateOrderSql, new
                        {
                            newRehearsalHours = newRehearsalHours,
                            order_id = bookingScheduleDto.order_id,
                            oldRehearsalHours = oldRehearsalHours,
                        }, transaction);
                    }


                    // lưu thông tin đặt sân
                    string insertParentSql;
                    if (bookingScheduleDto.id != null && bookingScheduleDto.id != 0)
                    {
                        // xoa các chi tiết cũ
                        string deleteBookingScheduleOldQuery = @"DELETE FROM booking_pitches WHERE code = @code";
                        if(bookingScheduleDto.booking_type == "event_booking" && bookingScheduleDto.member_events == null)
                        {
                            deleteBookingScheduleOldQuery  += "  and member_id is null ";
                        }
                        await _dbConnection.ExecuteAsync(deleteBookingScheduleOldQuery, new { code = bookingScheduleDto.code }, transaction);

                        // Trường hợp có id → chèn thủ công
                        insertParentSql = @"INSERT INTO booking_pitches 
                        (id, code, member_id, order_id, note, tenant_id, start_date, end_date, discount_type, discount, is_mon, is_tus, is_wed, is_thurs, is_fri, is_sat, is_sun, member_payment, deposit_amount, total_amount, final_total_amount, branch_id, employee_id, user_id,
                        is_month, is_day, is_event, is_cycle, is_fixed, unit_price, time_start, time_end, max_hour, quantity_ticket_max, quantity_ticket_min, booking_type,
                        revenue_max,label,level, tax_id , tax_amount, is_app, payment_status_app, is_discount_area,transaction_id)
                        VALUES
                        (@id, @code, @member_id, @order_id, @note, @tenant_id, @start_date, @end_date, @discount_type, @discount, @is_mon, @is_tus, @is_wed, @is_thurs, @is_fri, @is_sat, @is_sun, @member_payment, @deposit_amount, @total_amount, @final_total_amount, @branch_id, @employee_id, @user_id,
                        @is_month, @is_day, @is_event, @is_cycle, @is_fixed, @unit_price, @time_start, @time_end, @max_hour, @quantity_ticket_max, @quantity_ticket_min, @booking_type, 
                        @revenue_max,@label,@level,@tax_id , @tax_amount, @is_app, @payment_status_app, @is_discount_area, @transaction_id);

                        SELECT @id;";

                    }
                    else
                    {
                        insertParentSql = @"INSERT INTO booking_pitches 
                                            (code, member_id,order_id, note, tenant_id, start_date, end_date, discount_type, discount,is_mon,is_tus,is_wed,is_thurs,is_fri,is_sat,is_sun, member_payment, deposit_amount, total_amount, final_total_amount, branch_id, employee_id, user_id,
                                            is_month, is_day,is_event, is_cycle, is_fixed,unit_price, time_start,time_end,max_hour,quantity_ticket_max, quantity_ticket_min, booking_type, revenue_max,label,level,tax_id , tax_amount, is_app, payment_status_app, is_discount_area, transaction_id)
                                            VALUES
                                            (@code, @member_id, @order_id, @note, @tenant_id, @start_date,@end_date, @discount_type, @discount,@is_mon,@is_tus,@is_wed,@is_thurs,@is_fri,@is_sat,@is_sun, @member_payment, @deposit_amount, @total_amount,@final_total_amount, @branch_id, @employee_id, @user_id,
                                            @is_month, @is_day,@is_event,@is_cycle,@is_fixed,@unit_price,@time_start,@time_end,@max_hour,@quantity_ticket_max, @quantity_ticket_min, @booking_type, @revenue_max,@label,@level,@tax_id , @tax_amount, @is_app, @payment_status_app, @is_discount_area, @transaction_id);

                                            SELECT LAST_INSERT_ID();";

                    }
                    if (string.IsNullOrEmpty(bookingScheduleDto.discount_type) || bookingScheduleDto.discount_type == "string")
                    {
                        bookingScheduleDto.discount_type = "fixed";
                        bookingScheduleDto.discount = 0;
                    }
                    if(bookingScheduleDto.booking_type == "event_booking")
                    {
                        bookingScheduleDto.discount = null; // nếu là đặt sân sự kiện thì không có tiền cọc
                        bookingScheduleDto.discount_type = null;
                        bookingScheduleDto.tax_id = null; // nếu là đặt sân sự kiện thì không có thuế
                        bookingScheduleDto.tax_amount = null; // nếu là đặt sân sự kiện thì không có thuế
                    }
                    var parentId = await _dbConnection.ExecuteScalarAsync<uint>(insertParentSql, bookingScheduleDto, transaction);
                    bookingScheduleDto.id = parentId;
                    var sqlBuilder = new StringBuilder();
                    var parameters = new DynamicParameters();

                    
                    if (bookingScheduleDto.detail != null
                        && bookingScheduleDto.detail.Count > 0)
                    {
                        int i = 0;
                        foreach (var item in bookingScheduleDto.detail)
                        {
                            
                            sqlBuilder.Append($@"INSERT INTO booking_pitches
                                            (code,parent_id, order_id, line_id, unit_price, time_start, time_end, max_hour, total_amount,start_date,end_date,
                                             tenant_id,member_id,branch_id, employee_id, user_id,is_mon,is_tus, is_wed, is_thurs ,is_fri,is_sat,is_sun,
                                             is_month, is_day, is_event, is_cycle, is_fixed, booking_type,quantity_ticket_max, quantity_ticket_min,revenue_max,label,level, quantity_ticket , discount, discount_type, tax_id, tax_amount, is_app, payment_status_app, is_discount_area)
                                            VALUES
                                            (@code,@parent_id{i}, @order_id, @line_id{i}, @unit_price{i}, @time_start{i}, @time_end{i}, @max_hour{i},@total_amount{i},@start_date{i},@end_date{i} ,
                                            @tenant_id,@member_id{i},@branch_id, @employee_id, @user_id,@is_mon{i},@is_tus{i},@is_wed{i},@is_thurs{i},@is_fri{i},@is_sat{i},@is_sun{i}, 
                                            @is_month, @is_day,@is_event,@is_cycle,@is_fixed, @booking_type,@quantity_ticket_max{i}, @quantity_ticket_min{i},@revenue_max{i},@label,@level,@quantity_ticket{i},@discount{i}, @discount_type{i}, @tax_id{i}, @tax_amount{i} , @is_app{i} , @payment_status_app{i}, @is_discount_area{i});");
                            //uint? quantity_tket_max = item.line_id != null && item.line_id!=0 ? (uint)bookingScheduleDto.quantity_ticket_max : null;
                            int? quantityTicketMax = (item.line_id != null && item.line_id != 0)
                            ? bookingScheduleDto.quantity_ticket_max
                            : null;
                            parameters.Add("code", bookingScheduleDto.code);
                            parameters.Add($"parent_id{i}", parentId);
                            parameters.Add($"order_id", bookingScheduleDto.order_id);
                            parameters.Add($"line_id{i}", item.line_id);
                            parameters.Add($"unit_price{i}", item.unit_price);
                            parameters.Add($"time_start{i}", item.time_start);
                            parameters.Add($"time_end{i}", item.time_end);
                            parameters.Add($"max_hour{i}", item.max_hour);
                            parameters.Add($"start_date{i}", item.start_date);
                            parameters.Add($"end_date{i}", item.end_date);
                            parameters.Add($"tenant_id", bookingScheduleDto.tenant_id);
                            parameters.Add($"user_id", bookingScheduleDto.user_id);
                            parameters.Add($"member_id{i}",bookingScheduleDto.booking_type != "event_booking" ? bookingScheduleDto.member_id:item.member_id);
                            parameters.Add($"branch_id", bookingScheduleDto.branch_id);
                            parameters.Add($"employee_id", bookingScheduleDto.employee_id);
                            parameters.Add($"total_amount{i}", item.total_amount);
                            parameters.Add($"is_mon{i}", item.is_mon);
                            parameters.Add($"is_tus{i}", item.is_tus);
                            parameters.Add($"is_wed{i}", item.is_wed);
                            parameters.Add($"is_thurs{i}", item.is_thurs);
                            parameters.Add($"is_fri{i}", item.is_fri);
                            parameters.Add($"is_sat{i}", item.is_sat);
                            parameters.Add($"is_sun{i}", item.is_sun);
                            parameters.Add($"is_day", bookingScheduleDto.is_day);
                            parameters.Add($"is_month", bookingScheduleDto.is_month);
                            parameters.Add($"is_event", bookingScheduleDto.is_event);
                            parameters.Add($"is_cycle", bookingScheduleDto.is_cycle);
                            parameters.Add($"is_fixed", bookingScheduleDto.is_fixed);
                            parameters.Add($"booking_type", bookingScheduleDto.booking_type);
                            parameters.Add($"quantity_ticket_max{i}", (item.line_id != null && item.line_id != 0) ? bookingScheduleDto.quantity_ticket_max: null);
                            parameters.Add($"quantity_ticket_min{i}", (item.line_id != null && item.line_id != 0) ? bookingScheduleDto.quantity_ticket_min : null); 
                            parameters.Add($"revenue_max{i}", (item.line_id != null && item.line_id != 0) ? bookingScheduleDto.revenue_max : null);
                            parameters.Add($"quantity_ticket{i}", item.quantity_ticket);
                            parameters.Add($"label", bookingScheduleDto.label);
                            parameters.Add($"level", bookingScheduleDto.level);
                            parameters.Add($"discount{i}",  item.discount );
                            parameters.Add($"discount_type{i}", item.discount_type );
                            parameters.Add($"tax_id{i}",  item.tax_id );
                            parameters.Add($"tax_amount{i}", item.tax_amount);
                            parameters.Add($"is_app{i}", bookingScheduleDto.is_app);
                            parameters.Add($"payment_status_app{i}", bookingScheduleDto.payment_status_app);
                            parameters.Add($"is_discount_area{i}", bookingScheduleDto.is_discount_area);

                            i++;
                        }

                        await _dbConnection.ExecuteAsync(sqlBuilder.ToString(), parameters, transaction);
                    }
                    if (bookingScheduleDto.deposit_amount > 0)
                    {
                        // kiêmr tra xem có deposit hay không
                        string checkDepositSql = @"SELECT total_money FROM gym_incomes 
                                                    WHERE refer_id = @refer_id AND refer_type = 'booking_pitch' 
                                                    AND tenant_id = @tenant_id and total_money>0";
                        var depositExists = await _dbConnection.ExecuteScalarAsync<decimal?>(checkDepositSql, new
                        {
                            refer_id = parentId,
                            tenant_id = bookingScheduleDto.tenant_id
                        }, transaction);
                        if (depositExists == null)
                        {
                            string insertDepositSql = @"INSERT INTO gym_incomes 
                                                    (code, order_date, refer_id, refer_type, payment_type,
                                                     total_money, payment_method, member_id, employee_id,
                                                     tenant_id, created_id, updated_id, branch_id, created_at, updated_at, payment_reason)
                                                    VALUES
                                                    (@code, @order_date, @refer_id, @refer_type, @payment_type,
                                                     @total_money, @payment_method, @member_id, @employee_id,
                                                     @tenant_id, @created_id,@updated_id, @branch_id, NOW(), NOW(),'Đặt cọc tiền sân');";

                            if (string.IsNullOrEmpty(bookingScheduleDto.payment_reason) || bookingScheduleDto.payment_reason == "string")
                            {
                                bookingScheduleDto.payment_reason = "Đặt cọc sân cho đơn " + bookingScheduleDto.code;
                            }
                            await _dbConnection.ExecuteAsync(insertDepositSql, new
                            {
                                code = CodeGenerator.GenerateCode(),
                                order_date = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
                                refer_id = parentId,
                                refer_type = "booking_pitch",
                                payment_type = bookingScheduleDto.payment_type ?? "cash",
                                total_money = bookingScheduleDto.deposit_amount,
                                payment_method = bookingScheduleDto.payment_method ?? "debit",
                                member_id = bookingScheduleDto.member_id,
                                tenant_id = bookingScheduleDto.tenant_id,
                                created_id = bookingScheduleDto.user_id,
                                updated_id = bookingScheduleDto.user_id,
                                employee_id = bookingScheduleDto.employee_id,
                                branch_id = bookingScheduleDto.branch_id
                            }, transaction);
                        }
                        else if (depositExists != bookingScheduleDto.deposit_amount)
                        {
                            // cập nhật deposit nếu đã có
                            string updateDepositSql = @"UPDATE gym_incomes 
                                                        SET total_money = @total_money, updated_at = NOW(), updated_id = @updated_id 
                                                        WHERE refer_id = @refer_id AND refer_type = 'booking_pitch' 
                                                        AND tenant_id = @tenant_id";
                            await _dbConnection.ExecuteAsync(updateDepositSql, new
                            {
                                total_money = bookingScheduleDto.deposit_amount,
                                updated_id = bookingScheduleDto.user_id,
                                refer_id = parentId,
                                tenant_id = bookingScheduleDto.tenant_id
                            }, transaction);
                        }
                    }

                    // lưu thông tin dịch vụ
                    if (bookingScheduleDto.products!=null && bookingScheduleDto.products.Count>0)
                    {
                        // xóa các sản phẩm dịch vụ cũ
                        string deleteProductsOldQuery = @"DELETE FROM book_line_products WHERE booking_pitch_id = @booking_pitch_id";
                        await _dbConnection.ExecuteAsync(deleteProductsOldQuery, new { booking_pitch_id = parentId }, transaction);

                        // Thêm các sản phẩm dịch vụ mới
                        
                        var insertProductSql = new StringBuilder();
                        var parametersProductSql = new DynamicParameters();
                        int i= 0;
                       
                        foreach (var item in bookingScheduleDto.products)
                        {
                            if(string.IsNullOrEmpty(item.line_discount_type)|| item.line_discount_type=="string")
                            {
                                item.line_discount_type = "fixed";
                            }
                            insertProductSql.Append( @$"INSERT INTO book_line_products 
                                                    (booking_pitch_id, product_id, variation_id, unit_id, quantity, unit_price, line_discount_type, line_discount_amount, f_convert, id_sort, sell_line_note , product_type, tax_id,tax_amount)
                                                    VALUES
                                                    (@booking_pitch_id, @product_id{i}, @variation_id{i}, @unit_id{i}, @quantity{i}, @unit_price{i}, @line_discount_type{i}, @line_discount_amount{i}, @f_convert{i}, @id_sort{i}, @sell_line_note{i},@product_type{i}, @tax_id{i}, @tax_amount{i}); ");

                            parametersProductSql.Add($"product_id{i}", item.product_id);
                            parametersProductSql.Add($"variation_id{i}", item.variation_id);
                            parametersProductSql.Add($"unit_id{i}", item.unit_id);
                            parametersProductSql.Add($"quantity{i}", item.quantity);
                            parametersProductSql.Add($"unit_price{i}", item.unit_price);
                            parametersProductSql.Add($"line_discount_type{i}", item.line_discount_type ?? "fixed");
                            parametersProductSql.Add($"line_discount_amount{i}", item.line_discount_amount ?? 0);
                            parametersProductSql.Add($"f_convert{i}", item.f_convert ?? 1);
                            parametersProductSql.Add($"id_sort{i}", item.id_sort ?? 0);
                            parametersProductSql.Add($"sell_line_note{i}", item.sell_line_note ?? "");
                            parametersProductSql.Add($"booking_pitch_id", parentId);
                            parametersProductSql.Add($"product_type{i}", item.product_type ?? "single");
                            parametersProductSql.Add($"tax_id{i}", item.tax_id);
                            parametersProductSql.Add($"tax_amount{i}", item.tax_amount);

                            i++;

                        }

                        await _dbConnection.ExecuteAsync(insertProductSql.ToString(), parametersProductSql, transaction);
                    }

                    // Commit giao dịch nếu mọi thứ thành công
                    transaction.Commit();
                    _dbConnection.Close();
                    var result = new
                    {
                        meta = metaResponse,
                        data = bookingScheduleDto
                    };
                    
                    // AFTER successful commit and before returning (re-open connection if needed for notification)
                    try
                    {
                        if (_dbConnection.State != System.Data.ConnectionState.Open)
                            _dbConnection.Open();

                        // Simple heuristic: send booking_created notification to main member if available
                        if (bookingScheduleDto.member_id.HasValue)
                        {
                            // Build a lightweight message
                            var notificationService = new FirebaseNotificationService(_dbConnection,
                                new ConfigurationBuilder()
                                    .AddJsonFile("appsettings.json", optional: true)
                                    .AddEnvironmentVariables()
                                    .Build());

                            await notificationService.SendBookingCreatedAsync(
                                bookingId: parentId,
                                memberId: bookingScheduleDto.member_id.Value,
                                causerUserId: bookingScheduleDto.user_id ?? 0,
                                title:bookingScheduleDto.id==null? "Đặt lịch thành công" : "Sửa lịch thành công",
                                body: $"Mã lịch: {bookingScheduleDto.code}",
                                ct: CancellationToken.None);
                        }
                    }
                    catch { /* swallow notification errors */ }

                    return JsonSerializer.Serialize(result);
                }
                catch (Exception ex)
                {
                    // Rollback giao dịch nếu có lỗi
                    transaction.Rollback();
                    _dbConnection.Close();
                    metaResponse.status_code = 1;
                    metaResponse.message = "Lỗi khi thực hiện giao dịch: " + ex.Message + "| StackTrace: " + ex.StackTrace;
                    return JsonSerializer.Serialize(new
                    {
                        meta = metaResponse,
                        data = new List<object>()
                    });
                }
            }
        }
    }
}
