using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using Dapper;
using GolfService.Application.Common.Dtos.Booking_pitch.RequestDto;
using GolfService.Application.Common.Dtos.Booking_pitch.Response;
using GolfService.Share.SeeWork;

namespace GolfService.Infrastructure.Helper.booking_pitchs
{
    public static class CheckConflictDayBooking
    {
        public static async Task<string> CheckAsync(BookingScheduleDto bookingScheduleDto , IDbConnection _dbConnection)
        {
            MetaRespones metaResponse = new MetaRespones();
            try
            {
                string BookingScheduleQuery = @"select bp.id,bp.line_id, bp.start_date, bp.end_date, bp.parent_id, bp.time_start ,bp.time_end
                                            from booking_pitches bp  ";
                var whereQuery= new StringBuilder(@" where bp.start_date >= @StartDate and bp.end_date <= @EndDate and bp.tenant_id = @TenantId 
                                            and (bp.parent_id is not null and bp.is_cancel = 0) ");
                var parameters = new DynamicParameters();
                parameters.Add("@StartDate", $"{bookingScheduleDto.start_date}");
                parameters.Add("@EndDate", $"{bookingScheduleDto.end_date}");
                parameters.Add("@TenantId", bookingScheduleDto.tenant_id); // Giả sử tenant_id là 1, có thể thay đổi theo yêu cầu

                if(bookingScheduleDto.id!=0 && bookingScheduleDto.id != null)
                {
                    whereQuery.Append(" and bp.code != @code ");
                    parameters.Add("@code", bookingScheduleDto.code);
                }
                var bookingDaySchedule = await _dbConnection.QueryAsync<VisualDayResDto>(BookingScheduleQuery+whereQuery.ToString(), parameters);
                var overlappedDetails = new List<object>();

                foreach (var detail in bookingScheduleDto.detail)
                {
                    var detailStart = DateTime.Parse(detail.start_date);
                    var detailEnd = DateTime.Parse(detail.end_date);

                    var conflict = bookingDaySchedule.FirstOrDefault(db =>
                        db.line_id == detail.line_id &&
                        db.start_date < detailEnd &&
                        db.end_date > detailStart
                    );

                    if (conflict != null)
                    {
                        overlappedDetails.Add(new
                        {
                            line_id = detail.line_id,
                            detail_start = detail.start_date,
                            detail_end = detail.end_date,
                            db_start = conflict.start_date,
                            db_end = conflict.end_date,
                        });
                    }
                }
                if (overlappedDetails.Any())
                {
                    // Trả về hoặc throw exception
                    // Gán giá trị cho metaResponse
                    metaResponse.status_code = 1;
                    metaResponse.message = "Có lịch bị trùng";
                    return JsonSerializer.Serialize(new
                    {
                        meta = metaResponse,
                        request= bookingScheduleDto,
                        data = overlappedDetails
                    });
                }
                return "ok";
            }
            catch (Exception ex)
            {
                // Gán giá trị cho metaResponse
                metaResponse.status_code = 1;
                metaResponse.message = ex.Message;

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
