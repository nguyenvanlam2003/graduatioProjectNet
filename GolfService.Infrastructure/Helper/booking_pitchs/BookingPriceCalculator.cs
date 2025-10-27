using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using Dapper;
using GolfService.Application.Common.Dtos.Booking_pitch.RequestDto;
using GolfService.Share.SeeWork;

namespace GolfService.Infrastructure.Helper.booking_pitchs
{
    public static class BookingPriceCalculator
    {
        public async static Task<(BookingScheduleDto bookingScheduleDto, string ErrorMessage)> CalculateAsync(BookingScheduleDto bookingScheduleDto, IDbConnection _dbConnection)
        {
            var metaResponse = new MetaRespones();

            // lấy giảm giá theo hạng hội viên

            if (bookingScheduleDto.member_id != null && bookingScheduleDto.member_id != 0 && (bookingScheduleDto.discount == null || bookingScheduleDto.discount == 0))
            {
                var DiscountQuery = @"select mr.discount_type, mr.discount, m.id , mr.id as rank_id  from members m 
                                        join membership_rank mr on mr.id = m.level 
                                        where m.`level` is not null and m.id = @member_id";
                var rawDiscount = await _dbConnection.QueryFirstOrDefaultAsync(DiscountQuery, new { member_id = bookingScheduleDto.member_id });
                if (rawDiscount != null)
                {
                    bookingScheduleDto.discount_type = rawDiscount.discount_type;
                    bookingScheduleDto.discount = rawDiscount.discount;
                }

            }

            List<uint> lineIds = bookingScheduleDto.detail
                              .Where(x => x.line_id.HasValue)
                              .Select(x => (uint)x.line_id.Value)
                              .ToList();
            if (lineIds == null || lineIds.Count <= 0)
            {
                lineIds = bookingScheduleDto.line_ids;
            }
            string pricesQuery = @"select bpp.id, bpp.name,bpp.price,bpp.time_from,bpp.time_to, bpp.is_mon,bpp.is_tus,bpp.is_wed ,bpp.is_thurs,
                                    bpp.is_fri ,bpp.is_sat , bpp.is_sun , bpp.category_id , ll.id as line_id from  booking_pitch_prices bpp 
                                    join categories c on c.id=bpp.category_id
                                    join line_list ll on ll.category_id =c.id
                                    where c.category_type ='group_pitch' and ll.id IN @lineIds and bpp.branch_id = @branch_id";


            var rawPrices = await _dbConnection.QueryAsync(pricesQuery, new { lineIds = lineIds, branch_id = bookingScheduleDto.branch_id });

            decimal totalAmount = 0;

            foreach (var item in bookingScheduleDto.detail)
            {
                if (string.IsNullOrEmpty(item.start_date) || item.start_date == "string")
                {
                    metaResponse.status_code = 1;
                    metaResponse.message = "Chưa có thời gian bắt đầu";
                    return (null, JsonSerializer.Serialize(new { meta = metaResponse, data = new List<object>() }));
                }
                if (string.IsNullOrEmpty(item.end_date) || item.end_date == "string")
                {
                    metaResponse.status_code = 1;
                    metaResponse.message = "Chưa có thời gian kết thúc";
                    return (null, JsonSerializer.Serialize(new { meta = metaResponse, data = new List<object>() }));
                }
                item.time_end = DateTimeHelper.GetTime(item.end_date)?.ToString(@"hh\:mm\:ss");
                item.time_start = DateTimeHelper.GetTime(item.start_date)?.ToString(@"hh\:mm\:ss");
                if (item.time_start != null && item.time_end != null)
                {
                    var duration = DateTime.Parse(item.end_date) - DateTime.Parse(item.start_date);
                    item.max_hour = (decimal)Math.Round(duration.TotalHours, 1);
                }
                var start = DateTime.Parse(item.start_date);
                var end = DateTime.Parse(item.end_date);
                decimal totalAmountDetail = 0;

                while (start < end)
                {
                    // Nếu còn đủ 1 tiếng thì lấy 1 tiếng, không thì lấy phần còn lại
                    var next = start.AddHours(0.5);
                    if (next > end) next = end;

                    var slotStart = start.TimeOfDay;
                    var slotEnd = next.TimeOfDay;
                    var day = start.DayOfWeek;

                    // So sánh với bảng giá (rawPrices) theo line_id và khoảng giờ
                    var matchedPrice = rawPrices.FirstOrDefault(p =>
                        p.line_id == item.line_id &&
                        p.time_from <= slotStart &&
                        p.time_to >= slotEnd &&
                        (
                            (item.is_mon == p.is_mon) ||
                            (item.is_tus == p.is_tus) ||
                            (item.is_wed == p.is_wed) ||
                            (item.is_thurs == p.is_thurs) ||
                            (item.is_fri == p.is_fri) ||
                            (item.is_sat == p.is_sat) ||
                            (item.is_sun == p.is_sun)
                        )
                    );

                    if (matchedPrice != null)
                    {
                        decimal hourDiff = (decimal)(next - start).TotalHours; // 1 hoặc 0.5
                        item.total_amount += (decimal)(matchedPrice.price * hourDiff);
                    }

                    start = next;
                }
                totalAmount += (decimal)item.total_amount;

            }
            bookingScheduleDto.final_total_amount = totalAmount;
            if (bookingScheduleDto.total_amount == null || bookingScheduleDto.total_amount == 0)
            {
                bookingScheduleDto.total_amount = totalAmount;
                bookingScheduleDto.final_total_amount = totalAmount - bookingScheduleDto.deposit_amount;
            }
            if (bookingScheduleDto.discount != 0 && bookingScheduleDto.discount != null && !string.IsNullOrEmpty(bookingScheduleDto.discount_type) && bookingScheduleDto.discount_type != "string")
            {
                if (bookingScheduleDto.discount_type == "percent")
                {
                    bookingScheduleDto.final_total_amount = bookingScheduleDto.total_amount - (bookingScheduleDto.total_amount * (decimal)bookingScheduleDto.discount / 100);
                }
                else if (bookingScheduleDto.discount_type == "fixed")
                {
                    bookingScheduleDto.final_total_amount = bookingScheduleDto.total_amount - (decimal)bookingScheduleDto.discount;
                }
            }
            if (bookingScheduleDto.tax_id != null && bookingScheduleDto.tax_id > 0)
            {
                var taxQuery = @"select amount from tax_rates where id = @taxId";
                var taxRate = await _dbConnection.QueryFirstOrDefaultAsync<decimal>(taxQuery, new { taxId = bookingScheduleDto.tax_id });

                bookingScheduleDto.tax_amount = (bookingScheduleDto.final_total_amount * taxRate) / 100;
                bookingScheduleDto.final_total_amount += bookingScheduleDto.tax_amount;
            }
            if (bookingScheduleDto.deposit_amount != null && bookingScheduleDto.deposit_amount != 0)
            {
                bookingScheduleDto.final_total_amount = bookingScheduleDto.final_total_amount - bookingScheduleDto.deposit_amount;
            }

            // chuyển đánh dấu thứ 
            bookingScheduleDto.is_mon ??= 0;
            bookingScheduleDto.is_tus ??= 0;
            bookingScheduleDto.is_wed ??= 0;
            bookingScheduleDto.is_thurs ??= 0;
            bookingScheduleDto.is_fri ??= 0;
            bookingScheduleDto.is_sat ??= 0;
            bookingScheduleDto.is_sun ??= 0;

            foreach (var item in bookingScheduleDto.detail)
            {
                item.is_mon ??= 0;
                item.is_tus ??= 0;
                item.is_wed ??= 0;
                item.is_thurs ??= 0;
                item.is_fri ??= 0;
                item.is_sat ??= 0;
                item.is_sun ??= 0;
            }
            return (bookingScheduleDto, null);
        }
    }
}
