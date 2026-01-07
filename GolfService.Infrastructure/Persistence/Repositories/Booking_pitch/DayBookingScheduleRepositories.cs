using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using System.Transactions;
using AutoMapper;
using AutoMapper.Execution;
using Dapper;
using GolfService.Application.Common.Dtos;
using GolfService.Application.Common.Dtos.Booking_pitch.RequestDto;
using GolfService.Application.Common.Dtos.Booking_pitch.Response;
using GolfService.Application.Common.Interfaces.Booking_pitch;
using GolfService.Infrastructure.Helper.booking_pitchs;
using GolfService.Infrastructure.Helper.Common;
using GolfService.Infrastructure.Notifications;
using GolfService.Share.Enums;
using GolfService.Share.SeeWork;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using static System.Runtime.InteropServices.JavaScript.JSType;
using static MassTransit.ValidationResultExtensions;
using static Microsoft.EntityFrameworkCore.DbLoggerCategory.Database;

namespace GolfService.Infrastructure.Persistence.Repositories.Booking_pitch
{
    public class DayBookingScheduleRepositories : IDayBookingScheduleRepositories
    {
        public readonly IDbConnection _dbConnection;
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly IMapper _mapper;
        private readonly ILogger<DayBookingScheduleRepositories> _logger;
        public DayBookingScheduleRepositories(IDbConnection dbConnection, IHttpContextAccessor httpContext, IMapper mapper, ILogger<DayBookingScheduleRepositories> logger)
        {
            _dbConnection = dbConnection;
            _httpContextAccessor = httpContext;
            _mapper = mapper;
            _logger = logger;
        }
        #region booking month schedule
        public async Task<string> BookingScheduleCycleMonthAsync(BookingScheduleDto BookingScheduleCycleMonthDto, CancellationToken cancellation)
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
                    BookingScheduleCycleMonthDto.tenant_id = string.IsNullOrEmpty(header.TenantId) != true ? uint.Parse(header.TenantId) : null;
                    BookingScheduleCycleMonthDto.user_id = string.IsNullOrEmpty(header.UserId) != true ? uint.Parse(header.UserId) : null;
                }
                // xu ly du lieu 

                if (!string.IsNullOrEmpty(BookingScheduleCycleMonthDto.start_date) && BookingScheduleCycleMonthDto.start_date != "string")
                {
                    BookingScheduleCycleMonthDto.start_date += " 00:00:00";
                }

                if (!string.IsNullOrEmpty(BookingScheduleCycleMonthDto.end_date) && BookingScheduleCycleMonthDto.end_date != "string")
                {
                    BookingScheduleCycleMonthDto.end_date += " 23:59:59";
                }

                if (string.IsNullOrEmpty(BookingScheduleCycleMonthDto.start_date) || BookingScheduleCycleMonthDto.start_date == "string")
                {
                    BookingScheduleCycleMonthDto.start_date = DateTime.Today.ToString("yyyy-MM-dd") + " 00:00:00";
                }

                if (string.IsNullOrEmpty(BookingScheduleCycleMonthDto.end_date) || BookingScheduleCycleMonthDto.end_date == "string")
                {
                    // Parse start_date thành DateTime
                    var startDateTime = DateTime.Parse(BookingScheduleCycleMonthDto.start_date);

                    // Tìm ngày cuối cùng của tháng
                    var lastDayOfMonth = new DateTime(startDateTime.Year, startDateTime.Month,
                        DateTime.DaysInMonth(startDateTime.Year, startDateTime.Month));

                    // Gán end_date = ngày cuối tháng + giờ 23:59:59
                    BookingScheduleCycleMonthDto.end_date = lastDayOfMonth.ToString("yyyy-MM-dd") + " 23:59:59";
                }

                // kiem tra ngay xem co bi trung hay khong
                var checkConflict = await CheckConflictDayBooking.CheckAsync(BookingScheduleCycleMonthDto, _dbConnection);
                if (checkConflict != "ok")
                {
                    return checkConflict;
                }
                BookingScheduleCycleMonthDto.is_cycle = 1;
                BookingScheduleCycleMonthDto.booking_type = "cycle_month_booking";
                BookingScheduleCycleMonthDto.is_fixed = 1;
                DateTimeHelper.GetDayOfWeekMonthCycle(BookingScheduleCycleMonthDto);

                if (BookingScheduleCycleMonthDto.member_id == null && !string.IsNullOrEmpty(BookingScheduleCycleMonthDto.member_name))
                {
                    var memberId = await SaveNewMember.SaveNewMemberAsync(BookingScheduleCycleMonthDto, _dbConnection);
                    if (memberId != null) BookingScheduleCycleMonthDto.member_id = memberId;
                    else
                    {
                        metaResponse.status_code = 1;
                        metaResponse.message = "Không thể lưu khách hàng mới";
                        return JsonSerializer.Serialize(new { meta = metaResponse, data = new List<object>() });
                    }

                }
                // tinh toan gia tien
                var (resultDto, errorMessage) = await BookingPriceCalculator.CalculateAsync(BookingScheduleCycleMonthDto, _dbConnection);



                //var lineIds = BookingScheduleCycleMonthDto?.detail?
                //              .Where(x => x.line_id.HasValue)
                //              .Select(x => (int)x.line_id.Value)
                //              .ToList();
                //var rawPrices = await TablePricePitch.GetTablePricePitchSql(lineIds, _dbConnection);
                //decimal totalAmount = 0;
                //foreach (var item in BookingScheduleCycleMonthDto.detail)
                //{
                //    if (string.IsNullOrEmpty(item.start_date) || item.start_date == "string")
                //    {
                //        metaResponse.status_code = 1;
                //        metaResponse.message = "Chưa có thời gian bắt đầu";
                //        return JsonSerializer.Serialize(new { meta = metaResponse, data = item });
                //    }
                //    if (string.IsNullOrEmpty(item.end_date) || item.end_date == "string")
                //    {
                //        metaResponse.status_code = 1;
                //        metaResponse.message = "Chưa có thời gian kết thúc";
                //        return JsonSerializer.Serialize(new { meta = metaResponse, data = item });
                //    }
                //    item.time_end = DateTimeHelper.GetTime(item.end_date)?.ToString(@"hh\:mm\:ss");
                //    item.time_start = DateTimeHelper.GetTime(item.start_date)?.ToString(@"hh\:mm\:ss");
                //    if (item.time_start != null && item.time_end != null)
                //    {
                //        var duration = TimeSpan.Parse(item.time_end) - TimeSpan.Parse(item.time_start);
                //        item.max_hour = (decimal)Math.Round(duration.TotalHours, 1);
                //    }
                //    if (item.unit_price == null || item.unit_price == 0)
                //    {
                //        var matched = rawPrices.FirstOrDefault(x => x.line_id == item.line_id);
                //        if (matched != null)
                //        {
                //            item.unit_price = (decimal)matched.total_price;
                //        }
                //    }
                //    totalAmount += (decimal)(item.unit_price * item.max_hour);



                //}
                //if (BookingScheduleCycleMonthDto.total_amount == null || BookingScheduleCycleMonthDto.total_amount == 0)
                //{
                //    BookingScheduleCycleMonthDto.total_amount = totalAmount;
                //}




                if (resultDto != null)
                {

                    var result = await SaveBookingSchedulePitch.SaveScheduleAsync(resultDto, _dbConnection);
                    return result;
                }
                return errorMessage;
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
            throw new NotImplementedException();
        }
        public async Task<string> BookingScheduleFixedMonthAsync(BookingScheduleDto BookingSheduleFixedMonthDto, CancellationToken cancellation)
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
                    BookingSheduleFixedMonthDto.tenant_id = string.IsNullOrEmpty(header.TenantId) != true ? uint.Parse(header.TenantId) : null;
                    BookingSheduleFixedMonthDto.user_id = string.IsNullOrEmpty(header.UserId) != true ? uint.Parse(header.UserId) : null;
                }

                // xu ly du lieu

                if (!string.IsNullOrEmpty(BookingSheduleFixedMonthDto.start_date) && BookingSheduleFixedMonthDto.start_date != "string")
                {
                    BookingSheduleFixedMonthDto.start_date += " 00:00:00";
                }

                if (!string.IsNullOrEmpty(BookingSheduleFixedMonthDto.end_date) && BookingSheduleFixedMonthDto.end_date != "string")
                {
                    BookingSheduleFixedMonthDto.end_date += " 23:59:59";
                }

                if (string.IsNullOrEmpty(BookingSheduleFixedMonthDto.start_date) || BookingSheduleFixedMonthDto.start_date == "string")
                {
                    BookingSheduleFixedMonthDto.start_date = DateTime.Today.ToString("yyyy-MM-dd") + " 00:00:00";
                }

                if (string.IsNullOrEmpty(BookingSheduleFixedMonthDto.end_date) || BookingSheduleFixedMonthDto.end_date == "string")
                {
                    // Parse start_date thành DateTime  
                    var startDateTime = DateTime.Parse(BookingSheduleFixedMonthDto.start_date);

                    // Tìm ngày cuối cùng của tháng
                    var lastDayOfMonth = new DateTime(startDateTime.Year, startDateTime.Month,
                        DateTime.DaysInMonth(startDateTime.Year, startDateTime.Month));

                    // Gán end_date = ngày cuối tháng + giờ 23:59:59
                    BookingSheduleFixedMonthDto.end_date = lastDayOfMonth.ToString("yyyy-MM-dd") + " 23:59:59";
                }
                var startDate = DateTime.Parse(BookingSheduleFixedMonthDto.start_date);
                var endDate = DateTime.Parse(BookingSheduleFixedMonthDto.end_date);

                var timeStart = TimeSpan.Parse(BookingSheduleFixedMonthDto.time_start);
                var timeEnd = TimeSpan.Parse(BookingSheduleFixedMonthDto.time_end);

                BookingSheduleFixedMonthDto.detail = new List<VisualDayScheduleDetailDto>();

                for (var date = startDate.Date; date <= endDate.Date; date = date.AddDays(1))
                {
                    bool isValidDay = (date.DayOfWeek == DayOfWeek.Monday && BookingSheduleFixedMonthDto.is_mon == 1)
                                   || (date.DayOfWeek == DayOfWeek.Tuesday && BookingSheduleFixedMonthDto.is_tus == 1)
                                   || (date.DayOfWeek == DayOfWeek.Wednesday && BookingSheduleFixedMonthDto.is_wed == 1)
                                   || (date.DayOfWeek == DayOfWeek.Thursday && BookingSheduleFixedMonthDto.is_thurs == 1)
                                   || (date.DayOfWeek == DayOfWeek.Friday && BookingSheduleFixedMonthDto.is_fri == 1)
                                   || (date.DayOfWeek == DayOfWeek.Saturday && BookingSheduleFixedMonthDto.is_sat == 1)
                                   || (date.DayOfWeek == DayOfWeek.Sunday && BookingSheduleFixedMonthDto.is_sun == 1);

                    if (isValidDay && BookingSheduleFixedMonthDto.line_ids != null)
                    {
                        foreach (var lineId in BookingSheduleFixedMonthDto.line_ids)
                        {
                            var startDateTime = date.Date + timeStart;
                            var endDateTime = date.Date + timeEnd;

                            var detailItem = new VisualDayScheduleDetailDto
                            {
                                start_date = startDateTime.ToString("yyyy-MM-dd HH:mm:ss"),
                                end_date = endDateTime.ToString("yyyy-MM-dd HH:mm:ss"),
                                time_start = timeStart.ToString(@"hh\:mm\:ss"),
                                time_end = timeEnd.ToString(@"hh\:mm\:ss"),
                                line_id = lineId
                            };
                            DateTimeHelper.ConvertDateToWeekday(detailItem);

                            BookingSheduleFixedMonthDto.detail.Add(detailItem);
                        }
                    }
                }
                // kiem tra ngay xem co bi trung hay khong
                var checkConflict = await CheckConflictDayBooking.CheckAsync(BookingSheduleFixedMonthDto, _dbConnection);
                if (checkConflict != "ok")
                {
                    return checkConflict;
                }
                BookingSheduleFixedMonthDto.booking_type = "fixed_month_booking";
                BookingSheduleFixedMonthDto.is_fixed = 1;
                BookingSheduleFixedMonthDto.is_month = 1;



                if (BookingSheduleFixedMonthDto.member_id == null && !string.IsNullOrEmpty(BookingSheduleFixedMonthDto.member_name))
                {
                    var memberId = await SaveNewMember.SaveNewMemberAsync(BookingSheduleFixedMonthDto, _dbConnection);
                    if (memberId != null) BookingSheduleFixedMonthDto.member_id = memberId;
                    else
                    {
                        metaResponse.status_code = 1;
                        metaResponse.message = "Không thể lưu khách hàng mới";
                        return JsonSerializer.Serialize(new { meta = metaResponse, data = new List<object>() });
                    }

                }
                // tinh toan gia tien
                var (resultDto, errorMessage) = await BookingPriceCalculator.CalculateAsync(BookingSheduleFixedMonthDto, _dbConnection);
                if (resultDto != null)
                {
                    //return JsonSerializer.Serialize(new { resultDto});
                    var result = await SaveBookingSchedulePitch.SaveScheduleAsync(resultDto, _dbConnection);
                    return result;
                }
                return errorMessage;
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
            throw new NotImplementedException();
        }
        public async Task<string> UpdateBookingScheduleCycleMonthAsync(BookingScheduleDto UpdateBookingScheduleCycleMonthDto, CancellationToken cancellation)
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
                    UpdateBookingScheduleCycleMonthDto.tenant_id = string.IsNullOrEmpty(header.TenantId) != true ? uint.Parse(header.TenantId) : null;
                    UpdateBookingScheduleCycleMonthDto.user_id = string.IsNullOrEmpty(header.UserId) != true ? uint.Parse(header.UserId) : null;
                }
                // xu ly du lieu 

                if (!string.IsNullOrEmpty(UpdateBookingScheduleCycleMonthDto.start_date) && UpdateBookingScheduleCycleMonthDto.start_date != "string")
                {
                    UpdateBookingScheduleCycleMonthDto.start_date += " 00:00:00";
                }

                if (!string.IsNullOrEmpty(UpdateBookingScheduleCycleMonthDto.end_date) && UpdateBookingScheduleCycleMonthDto.end_date != "string")
                {
                    UpdateBookingScheduleCycleMonthDto.end_date += " 23:59:59";
                }

                if (string.IsNullOrEmpty(UpdateBookingScheduleCycleMonthDto.start_date) || UpdateBookingScheduleCycleMonthDto.start_date == "string")
                {
                    UpdateBookingScheduleCycleMonthDto.start_date = DateTime.Today.ToString("yyyy-MM-dd") + " 00:00:00";
                }

                if (string.IsNullOrEmpty(UpdateBookingScheduleCycleMonthDto.end_date) || UpdateBookingScheduleCycleMonthDto.end_date == "string")
                {
                    // Parse start_date thành DateTime
                    var startDateTime = DateTime.Parse(UpdateBookingScheduleCycleMonthDto.start_date);

                    // Tìm ngày cuối cùng của tháng
                    var lastDayOfMonth = new DateTime(startDateTime.Year, startDateTime.Month,
                        DateTime.DaysInMonth(startDateTime.Year, startDateTime.Month));

                    // Gán end_date = ngày cuối tháng + giờ 23:59:59
                    UpdateBookingScheduleCycleMonthDto.end_date = lastDayOfMonth.ToString("yyyy-MM-dd") + " 23:59:59";
                }

                // kiem tra ngay xem co bi trung hay khong
                var checkConflict = await CheckConflictDayBooking.CheckAsync(UpdateBookingScheduleCycleMonthDto, _dbConnection);
                if (checkConflict != "ok")
                {
                    return checkConflict;
                }
                UpdateBookingScheduleCycleMonthDto.is_cycle = 1;
                UpdateBookingScheduleCycleMonthDto.booking_type = "cycle_month_booking";
                UpdateBookingScheduleCycleMonthDto.is_fixed = 1;
                DateTimeHelper.GetDayOfWeekMonthCycle(UpdateBookingScheduleCycleMonthDto);

                // tinh toan gia tien

                if (UpdateBookingScheduleCycleMonthDto.member_id == null && !string.IsNullOrEmpty(UpdateBookingScheduleCycleMonthDto.member_name))
                {
                    var memberId = await SaveNewMember.SaveNewMemberAsync(UpdateBookingScheduleCycleMonthDto, _dbConnection);
                    if (memberId != null) UpdateBookingScheduleCycleMonthDto.member_id = memberId;
                    else
                    {
                        metaResponse.status_code = 1;
                        metaResponse.message = "Không thể lưu khách hàng mới";
                        return JsonSerializer.Serialize(new { meta = metaResponse, data = new List<object>() });
                    }

                }
                var (resultDto, errorMessage) = await BookingPriceCalculator.CalculateAsync(UpdateBookingScheduleCycleMonthDto, _dbConnection);

                if (resultDto != null)
                {
                    var result = await SaveBookingSchedulePitch.SaveScheduleAsync(resultDto, _dbConnection);
                    return result;
                }
                return errorMessage;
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

        public async Task<string> UpdateBookingScheduleFixedMonthAsync(BookingScheduleDto updateBookingScheduleFixedMonthDto, CancellationToken cancellation)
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
                    updateBookingScheduleFixedMonthDto.tenant_id = string.IsNullOrEmpty(header.TenantId) != true ? uint.Parse(header.TenantId) : null;
                    updateBookingScheduleFixedMonthDto.user_id = string.IsNullOrEmpty(header.UserId) != true ? uint.Parse(header.UserId) : null;
                }

                // xu ly du lieu

                if (!string.IsNullOrEmpty(updateBookingScheduleFixedMonthDto.start_date) && updateBookingScheduleFixedMonthDto.start_date != "string")
                {
                    updateBookingScheduleFixedMonthDto.start_date += " 00:00:00";
                }

                if (!string.IsNullOrEmpty(updateBookingScheduleFixedMonthDto.end_date) && updateBookingScheduleFixedMonthDto.end_date != "string")
                {
                    updateBookingScheduleFixedMonthDto.end_date += " 23:59:59";
                }

                if (string.IsNullOrEmpty(updateBookingScheduleFixedMonthDto.start_date) || updateBookingScheduleFixedMonthDto.start_date == "string")
                {
                    updateBookingScheduleFixedMonthDto.start_date = DateTime.Today.ToString("yyyy-MM-dd") + " 00:00:00";
                }

                if (string.IsNullOrEmpty(updateBookingScheduleFixedMonthDto.end_date) || updateBookingScheduleFixedMonthDto.end_date == "string")
                {
                    // Parse start_date thành DateTime  
                    var startDateTime = DateTime.Parse(updateBookingScheduleFixedMonthDto.start_date);

                    // Tìm ngày cuối cùng của tháng
                    var lastDayOfMonth = new DateTime(startDateTime.Year, startDateTime.Month,
                        DateTime.DaysInMonth(startDateTime.Year, startDateTime.Month));

                    // Gán end_date = ngày cuối tháng + giờ 23:59:59
                    updateBookingScheduleFixedMonthDto.end_date = lastDayOfMonth.ToString("yyyy-MM-dd") + " 23:59:59";
                }
                var startDate = DateTime.Parse(updateBookingScheduleFixedMonthDto.start_date);
                var endDate = DateTime.Parse(updateBookingScheduleFixedMonthDto.end_date);

                var timeStart = TimeSpan.Parse(updateBookingScheduleFixedMonthDto.time_start);
                var timeEnd = TimeSpan.Parse(updateBookingScheduleFixedMonthDto.time_end);

                updateBookingScheduleFixedMonthDto.detail = new List<VisualDayScheduleDetailDto>();

                for (var date = startDate.Date; date <= endDate.Date; date = date.AddDays(1))
                {
                    bool isValidDay = (date.DayOfWeek == DayOfWeek.Monday && updateBookingScheduleFixedMonthDto.is_mon == 1)
                                   || (date.DayOfWeek == DayOfWeek.Tuesday && updateBookingScheduleFixedMonthDto.is_tus == 1)
                                   || (date.DayOfWeek == DayOfWeek.Wednesday && updateBookingScheduleFixedMonthDto.is_wed == 1)
                                   || (date.DayOfWeek == DayOfWeek.Thursday && updateBookingScheduleFixedMonthDto.is_thurs == 1)
                                   || (date.DayOfWeek == DayOfWeek.Friday && updateBookingScheduleFixedMonthDto.is_fri == 1)
                                   || (date.DayOfWeek == DayOfWeek.Saturday && updateBookingScheduleFixedMonthDto.is_sat == 1)
                                   || (date.DayOfWeek == DayOfWeek.Sunday && updateBookingScheduleFixedMonthDto.is_sun == 1);

                    if (isValidDay && updateBookingScheduleFixedMonthDto.line_ids != null)
                    {
                        foreach (var lineId in updateBookingScheduleFixedMonthDto.line_ids)
                        {
                            var startDateTime = date.Date + timeStart;
                            var endDateTime = date.Date + timeEnd;

                            var detailItem = new VisualDayScheduleDetailDto
                            {
                                start_date = startDateTime.ToString("yyyy-MM-dd HH:mm:ss"),
                                end_date = endDateTime.ToString("yyyy-MM-dd HH:mm:ss"),
                                time_start = timeStart.ToString(@"hh\:mm\:ss"),
                                time_end = timeEnd.ToString(@"hh\:mm\:ss"),
                                line_id = lineId
                            };
                            DateTimeHelper.ConvertDateToWeekday(detailItem);

                            updateBookingScheduleFixedMonthDto.detail.Add(detailItem);
                        }
                    }
                }
                // kiem tra ngay xem co bi trung hay khong
                var checkConflict = await CheckConflictDayBooking.CheckAsync(updateBookingScheduleFixedMonthDto, _dbConnection);
                if (checkConflict != "ok")
                {
                    return checkConflict;
                }
                updateBookingScheduleFixedMonthDto.booking_type = "fixed_month_booking";
                updateBookingScheduleFixedMonthDto.is_fixed = 1;
                updateBookingScheduleFixedMonthDto.is_month = 1;

                // tinh toan gia tien
                if (updateBookingScheduleFixedMonthDto.member_id == null && !string.IsNullOrEmpty(updateBookingScheduleFixedMonthDto.member_name))
                {
                    var memberId = await SaveNewMember.SaveNewMemberAsync(updateBookingScheduleFixedMonthDto, _dbConnection);
                    if (memberId != null) updateBookingScheduleFixedMonthDto.member_id = memberId;
                    else
                    {
                        metaResponse.status_code = 1;
                        metaResponse.message = "Không thể lưu khách hàng mới";
                        return JsonSerializer.Serialize(new { meta = metaResponse, data = new List<object>() });
                    }

                }
                var (resultDto, errorMessage) = await BookingPriceCalculator.CalculateAsync(updateBookingScheduleFixedMonthDto, _dbConnection);
                if (resultDto != null)
                {

                    //return JsonSerializer.Serialize(new { resultDto});
                    var result = await SaveBookingSchedulePitch.SaveScheduleAsync(resultDto, _dbConnection);
                    return result;
                }
                return errorMessage;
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
            throw new NotImplementedException();
        }

        public async Task<string> UpdateBookingScheduleMonthChildAsync(BookingScheduleDto updateBookingScheduleMonthChildDto, CancellationToken cancellation)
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
                    updateBookingScheduleMonthChildDto.tenant_id = string.IsNullOrEmpty(header.TenantId) != true ? uint.Parse(header.TenantId) : null;
                    updateBookingScheduleMonthChildDto.user_id = string.IsNullOrEmpty(header.UserId) != true ? uint.Parse(header.UserId) : null;
                }

                // xu ly du lieu


                string getBookingScheduleQuery = "SELECT * FROM booking_pitches WHERE code = @code ";
                var existingBooking = (await _dbConnection.QueryAsync(getBookingScheduleQuery, new { code = updateBookingScheduleMonthChildDto.code })).ToList();

                if (existingBooking == null || !existingBooking.Any())
                {
                    metaResponse.status_code = 1;
                    metaResponse.message = "Không tìm thấy lịch đặt với mã code: " + updateBookingScheduleMonthChildDto.code;
                    return JsonSerializer.Serialize(new { meta = metaResponse, data = new List<object>() });
                }

                var updateChid = existingBooking.Where(x => x.id == updateBookingScheduleMonthChildDto.id).FirstOrDefault();

                var listDontUpdateChid = existingBooking.Where(x => x.id != updateBookingScheduleMonthChildDto.id && x.parent_id != null && x.is_cancel == 0).ToList();
                var updateParent = existingBooking.Where(x => x.id != updateBookingScheduleMonthChildDto.id && x.parent_id == null).FirstOrDefault();

                if (string.IsNullOrEmpty(updateBookingScheduleMonthChildDto.time_start) && updateBookingScheduleMonthChildDto.time_start == "string")
                {
                    updateBookingScheduleMonthChildDto.time_start = updateChid.time_start?.ToString(@"hh\:mm\:ss");
                }

                if (string.IsNullOrEmpty(updateBookingScheduleMonthChildDto.time_end) && updateBookingScheduleMonthChildDto.time_end == "string")
                {
                    updateBookingScheduleMonthChildDto.time_end = updateChid.time_end?.ToString(@"hh\:mm\:ss");
                }

                if (string.IsNullOrEmpty(updateBookingScheduleMonthChildDto.start_date) || updateBookingScheduleMonthChildDto.start_date == "string")
                {
                    updateBookingScheduleMonthChildDto.start_date = updateChid.start_date?.ToString("yyyy-MM-dd HH:mm:ss");
                }

                if (string.IsNullOrEmpty(updateBookingScheduleMonthChildDto.end_date) || updateBookingScheduleMonthChildDto.end_date == "string")
                {
                    updateBookingScheduleMonthChildDto.start_date = updateChid.end_date?.ToString("yyyy-MM-dd HH:mm:ss");
                }

                // kiem tra ngay xem co bi trung hay khong
                updateBookingScheduleMonthChildDto.detail = new List<VisualDayScheduleDetailDto>()
                {
                    new VisualDayScheduleDetailDto
                    {
                        start_date = updateBookingScheduleMonthChildDto.start_date + " " +updateBookingScheduleMonthChildDto.time_start,
                        end_date = updateBookingScheduleMonthChildDto.end_date + " "+updateBookingScheduleMonthChildDto.time_end,
                        line_id = updateBookingScheduleMonthChildDto.line_ids[0]
                    }
                };
                var checkConflict = await CheckConflictDayBooking.CheckAsync(updateBookingScheduleMonthChildDto, _dbConnection);
                if (checkConflict != "ok")
                {
                    return checkConflict;
                }
                DateTime date = DateTime.Parse(updateBookingScheduleMonthChildDto.start_date ?? DateTime.Now.ToString("yyyy-MM-dd"));
                switch (date.DayOfWeek)
                {
                    case DayOfWeek.Monday:
                        updateBookingScheduleMonthChildDto.is_mon = 1;
                        break;
                    case DayOfWeek.Tuesday:
                        updateBookingScheduleMonthChildDto.is_tus = 1;
                        break;
                    case DayOfWeek.Wednesday:
                        updateBookingScheduleMonthChildDto.is_wed = 1;
                        break;
                    case DayOfWeek.Thursday:
                        updateBookingScheduleMonthChildDto.is_thurs = 1;
                        break;
                    case DayOfWeek.Friday:
                        updateBookingScheduleMonthChildDto.is_fri = 1;
                        break;
                    case DayOfWeek.Saturday:
                        updateBookingScheduleMonthChildDto.is_sat = 1;
                        break;
                    case DayOfWeek.Sunday:
                        updateBookingScheduleMonthChildDto.is_sun = 1;
                        break;
                }

                var (resultDto, errorMessage) = await BookingPriceCalculator.CalculateAsync(updateBookingScheduleMonthChildDto, _dbConnection);
                if (resultDto != null)
                {
                    // Bắt đầu giao dịch
                    if (_dbConnection.State != ConnectionState.Open)
                    {
                        _dbConnection.Open();
                    }
                    using (var transaction = _dbConnection.BeginTransaction())
                    {
                        try
                        {
                            updateParent.total_amount = listDontUpdateChid.Sum(x => (decimal)x.total_amount) + updateBookingScheduleMonthChildDto.detail[0].total_amount;
                            decimal discountAmount = 0;
                            if (updateParent.discount_type == "fixed")
                            {
                                discountAmount = updateParent.discount;
                            }
                            else
                            {
                                discountAmount = updateParent.total_amount * updateParent.discount / 100;
                            }
                            updateParent.final_total_amount = updateParent.total_amount - updateParent.deposit_amount - discountAmount;

                            await _dbConnection.ExecuteAsync(@"UPDATE booking_pitches
                                                               SET total_amount = @TotalAmount,
                                                               final_total_amount = @FinalTotalAmount
                                                               WHERE id = @Id ", new
                            {
                                TotalAmount = updateParent.total_amount,
                                FinalTotalAmount = updateParent.final_total_amount,
                                Id = updateParent.id
                            }, transaction);
                            await _dbConnection.ExecuteAsync(@"UPDATE booking_pitches
                                                               SET start_date = @start_date, end_date= @end_date, time_start= @time_start, time_end= @time_end,total_amount= @total_amount,
                                                               line_id = @line_id, max_hour = @max_hour , is_cancel = 0
                                                               WHERE id = @Id ", new
                            {
                                start_date = updateBookingScheduleMonthChildDto.detail[0].start_date,
                                end_date = updateBookingScheduleMonthChildDto.detail[0].end_date,
                                time_start = updateBookingScheduleMonthChildDto.time_start,
                                time_end = updateBookingScheduleMonthChildDto.time_end,
                                total_amount = updateBookingScheduleMonthChildDto.detail[0].total_amount,
                                line_id = updateBookingScheduleMonthChildDto.detail[0].line_id,
                                max_hour = updateBookingScheduleMonthChildDto.detail[0].max_hour,
                                Id = updateBookingScheduleMonthChildDto.id
                            }, transaction);

                            //return JsonSerializer.Serialize(new
                            //{
                            //    updateParent,
                            //    resultDto
                            //});


                            // Commit giao dịch nếu mọi thứ thành công


                            transaction.Commit();
                            _dbConnection.Close();
                            var result = new
                            {
                                meta = metaResponse,
                                data = updateBookingScheduleMonthChildDto
                            };
                            return JsonSerializer.Serialize(result);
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
                return errorMessage;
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
            throw new NotImplementedException();
        }

        public async Task<string> DeleteBookingScheduleMonthChildAsync(int id, string code, CancellationToken cancellation)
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
                            (string.IsNullOrEmpty(header.TenantId) ? "tenant_Id is required." : string.Empty) +
                            (string.IsNullOrEmpty(header.UserId) ? " user_Id is required." : string.Empty);

                        return JsonSerializer.Serialize(new
                        {

                            meta = metaResponse,
                            data = new List<object>()
                        });
                    }
                }
                //  xu ly du lieu 
                string getBookingScheduleQuery = "SELECT * FROM booking_pitches WHERE code = @code";
                var existingBooking = (await _dbConnection.QueryAsync(getBookingScheduleQuery, new { code = code })).ToList();

                if (existingBooking == null || !existingBooking.Any())
                {
                    metaResponse.status_code = 1;
                    metaResponse.message = "Không tìm thấy lịch đặt với mã code: " + code;
                    return JsonSerializer.Serialize(new { meta = metaResponse, data = new List<object>() });
                }

                //var deleteChid = existingBooking.Where(x => x.id == id).FirstOrDefault();

                //var listDontDeleteChid = existingBooking.Where(x => x.id != id && x.parent_id != null && x.is_cancel == 0).ToList();
                //var updateParent = existingBooking.Where(x => x.id != id && x.parent_id == null).FirstOrDefault();
                // Bắt đầu giao dịch
                if (_dbConnection.State != ConnectionState.Open)
                {
                    _dbConnection.Open();
                }
                using (var transaction = _dbConnection.BeginTransaction())
                {
                    try
                    {
                        //// tinh tien sau khi huy ban ghi con
                        //updateParent.total_amount = listDontDeleteChid.Sum(x => (decimal)x.total_amount);
                        //decimal discountAmount = 0;
                        //if (updateParent.discount_type == "fixed")
                        //{
                        //    discountAmount = updateParent.discount;
                        //}
                        //else
                        //{
                        //    discountAmount = updateParent.total_amount * updateParent.discount / 100;
                        //}

                        //updateParent.final_total_amount = updateParent.total_amount - discountAmount;

                        //if (updateParent.tax_id != null && updateParent.tax_id != 0)
                        //{
                        //    updateParent.final_total_amount = updateParent.final_total_amount + (updateParent.final_total_amount * updateParent.tax_rate / 100);
                        //}
                        //updateParent.final_total_amount = updateParent.final_total_amount - updateParent.deposit_amount;

                        //await _dbConnection.ExecuteAsync(@"UPDATE booking_pitches
                        //                                       SET total_amount = @TotalAmount,
                        //                                       final_total_amount = @FinalTotalAmount
                        //                                       WHERE id = @Id ", new
                        //{
                        //    TotalAmount = updateParent.total_amount,
                        //    FinalTotalAmount = updateParent.final_total_amount,
                        //    Id = updateParent.id
                        //}, transaction);

                        // hủy 1 lịch con 
                        await _dbConnection.ExecuteAsync(@"UPDATE booking_pitches SET is_cancel = 1  WHERE id = @Id ", new
                        {
                            Id = id
                        }, transaction);



                        // Commit giao dịch nếu mọi thứ thành công


                        transaction.Commit();
                        _dbConnection.Close();
                        var result = new
                        {
                            meta = metaResponse,

                        };
                        return JsonSerializer.Serialize(result);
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
                metaResponse.message = ex.Message;

                var errorResult = new
                {
                    meta = metaResponse,
                    data = new List<object>()
                };

                return JsonSerializer.Serialize(errorResult);
            }
            throw new NotImplementedException();
        }

        public async Task<string> ChangeBookingScheduleMonthChildAsync(int id, string code, BookingScheduleChildAction action, CancellationToken cancellation)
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
                            (string.IsNullOrEmpty(header.TenantId) ? "tenant_Id is required." : string.Empty) +
                            (string.IsNullOrEmpty(header.UserId) ? " user_Id is required." : string.Empty);

                        return JsonSerializer.Serialize(new
                        {

                            meta = metaResponse,
                            data = new List<object>()
                        });
                    }
                }
                //  xu ly du lieu 
                string getBookingScheduleQuery = "SELECT * FROM booking_pitches WHERE code = @code";
                var existingBooking = (await _dbConnection.QueryAsync(getBookingScheduleQuery, new { code = code })).ToList();

                if (existingBooking == null || !existingBooking.Any())
                {
                    metaResponse.status_code = 1;
                    metaResponse.message = "Không tìm thấy lịch đặt với mã code: " + code;
                    return JsonSerializer.Serialize(new { meta = metaResponse, data = new List<object>() });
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
                        // khôi phục 1 lịch con 
                        if (action == BookingScheduleChildAction.cancel)
                        {
                            await _dbConnection.ExecuteAsync(@"UPDATE booking_pitches SET is_cancel = 1 WHERE id = @Id ", new
                            {
                                Id = id
                            }, transaction);
                        }
                        else if (action == BookingScheduleChildAction.restore)
                        {
                            // khôi phục lịch con
                            await _dbConnection.ExecuteAsync(
                                @"UPDATE booking_pitches SET is_cancel = 0 WHERE id = @Id",
                                new { Id = id },
                                transaction
                            );
                        }



                        // Commit giao dịch nếu mọi thứ thành công


                        transaction.Commit();
                        _dbConnection.Close();
                        var result = new
                        {
                            meta = metaResponse,

                        };
                        return JsonSerializer.Serialize(result);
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
                metaResponse.message = ex.Message;

                var errorResult = new
                {
                    meta = metaResponse,
                    data = new List<object>()
                };

                return JsonSerializer.Serialize(errorResult);
            }
            throw new NotImplementedException();
        }
        public async Task<string> MoveBookingScheduleAsync(MoveScheduleReqDto moveScheduleReqDto, CancellationToken cancellation)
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
                            (string.IsNullOrEmpty(header.TenantId) ? "tenant_Id is required." : string.Empty) +
                            (string.IsNullOrEmpty(header.UserId) ? " user_Id is required." : string.Empty);

                        return JsonSerializer.Serialize(new
                        {

                            meta = metaResponse,
                            request = moveScheduleReqDto,
                            data = new List<object>()
                        });
                    }
                }
                else
                {
                    moveScheduleReqDto.tenant_id = string.IsNullOrEmpty(header.TenantId) != true ? uint.Parse(header.TenantId) : null;
                    moveScheduleReqDto.user_id = string.IsNullOrEmpty(header.UserId) != true ? uint.Parse(header.UserId) : null;
                }

                if (string.IsNullOrEmpty(moveScheduleReqDto.start_date) || moveScheduleReqDto.start_date == "string")
                {
                    metaResponse.status_code = 1;
                    metaResponse.message = "Vui lòng nhập ngày cần chuyển ";

                    return JsonSerializer.Serialize(new
                    {

                        meta = metaResponse,
                        request = moveScheduleReqDto,
                        data = new List<object>()
                    });
                }
                // Kiểm tra định dạng ngày (yyyy-MM-dd)
                if (!DateTime.TryParseExact(
                        moveScheduleReqDto.start_date,
                        "yyyy-MM-dd",
                        CultureInfo.InvariantCulture,
                        DateTimeStyles.None,
                        out var startDate))
                {
                    metaResponse.status_code = 1;
                    metaResponse.message = "Ngày cần chuyển không đúng định dạng (yyyy-MM-dd)";
                    return JsonSerializer.Serialize(new
                    {
                        meta = metaResponse,
                        request = moveScheduleReqDto,
                        data = new List<object>()
                    });
                }
                var errorTimes = new List<string>();
                if (string.IsNullOrEmpty(moveScheduleReqDto.time_start) || moveScheduleReqDto.time_start == "string")
                {
                    errorTimes.Add("thời gian bắt đầu");
                }
                if (string.IsNullOrEmpty(moveScheduleReqDto.time_end) || moveScheduleReqDto.time_end == "string")
                {
                    errorTimes.Add("thời gian kết thúc");
                }
                if (errorTimes.Any())
                {
                    metaResponse.status_code = 1;
                    metaResponse.message = "Vui lòng nhập " + string.Join(" và ", errorTimes);

                    return JsonSerializer.Serialize(new
                    {
                        meta = metaResponse,
                        request = moveScheduleReqDto,
                        data = new List<object>()
                    });
                }
                if (!TimeSpan.TryParse(moveScheduleReqDto.time_start, out var start) ||
                    !TimeSpan.TryParse(moveScheduleReqDto.time_end, out var end))
                {
                    metaResponse.status_code = 1;
                    metaResponse.message = "Định dạng thời gian không hợp lệ (đúng dạng HH:mm:ss)";

                    return JsonSerializer.Serialize(new
                    {
                        meta = metaResponse,
                        request = moveScheduleReqDto,
                        data = new List<object>()
                    });
                }

                var duration = end - start;

                // số giờ thập phân
                decimal hours = (decimal)duration.TotalHours;

                string queryScheduleChild = @"Select bp.*
                                         from booking_pitches bp 
                                         where bp.id = @id or bp. transfer_id = @id";
                var scheduleChildRaw = await _dbConnection.QueryAsync(queryScheduleChild, new { id = moveScheduleReqDto.booking_id });
                if (scheduleChildRaw.Any(x => x.transfer_id != null))
                {
                    metaResponse.status_code = 1;
                    metaResponse.message = "Lịch đã được chuyển rồi";

                    return JsonSerializer.Serialize(new
                    {
                        meta = metaResponse,
                        request = moveScheduleReqDto,
                        data = new List<object>()
                    });
                }
                // Lấy detail list từ DB nhưng chỉ lấy bản ghi transfer_id == null
                var detailList = scheduleChildRaw
                            .Where(x => x.transfer_id == null)
                            .Select(x =>
                            {
                                var dto = _mapper.Map<VisualDayScheduleDetailDto>((object)x);
                                // override
                                dto.start_date = moveScheduleReqDto.start_date + " " + moveScheduleReqDto.time_start;
                                dto.end_date = moveScheduleReqDto.start_date + " " + moveScheduleReqDto.time_end;
                                dto.time_start = moveScheduleReqDto.time_start;
                                dto.time_end = moveScheduleReqDto.time_end;
                                dto.line_id = moveScheduleReqDto.line_id;
                                dto.total_amount = 0;
                                dto.transfer_id = (uint)moveScheduleReqDto.booking_id;
                                dto.tenant_id = (uint)moveScheduleReqDto.tenant_id;
                                dto.branch_id = moveScheduleReqDto.branch_id;
                                dto.employee_id = moveScheduleReqDto.employee_id;
                                dto.user_id = moveScheduleReqDto.user_id;
                                dto.max_hour = hours;
                                dto.is_mon = 0;
                                dto.is_tus = 0;
                                dto.is_wed = 0;
                                dto.is_thurs = 0;
                                dto.is_fri = 0;
                                dto.is_sat = 0;
                                dto.is_sun = 0;
                                return dto;
                            })
                            .ToList();


                BookingScheduleDto bookingScheduleDto = new BookingScheduleDto
                {
                    start_date = moveScheduleReqDto.start_date + " 00:00:00",
                    end_date = moveScheduleReqDto.start_date + " 23:59:59",
                    detail = detailList
                };

                var checkConflict = await CheckConflictDayBooking.CheckAsync(bookingScheduleDto, _dbConnection);
                if (checkConflict != "ok")
                {
                    return checkConflict;
                }
                DateTimeHelper.GetDayOfWeek(bookingScheduleDto);
                // Bắt đầu giao dịch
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
                        int i = 0;
                        foreach (var item in bookingScheduleDto.detail)
                        {

                            sqlBuilder.Append($@"INSERT INTO booking_pitches
                                            (code,parent_id, order_id, line_id, unit_price, time_start, time_end, max_hour, total_amount,start_date,end_date,
                                             tenant_id,member_id,branch_id, employee_id, user_id,is_mon,is_tus, is_wed, is_thurs ,is_fri,is_sat,is_sun,
                                             is_month, is_day, is_event, is_cycle, is_fixed, booking_type,quantity_ticket_max, quantity_ticket_min,revenue_max,label,level, quantity_ticket , discount, discount_type, tax_id, tax_amount, is_app, payment_status_app, is_discount_area, transfer_id )
                                            VALUES
                                            (@code,@parent_id{i}, @order_id, @line_id{i}, @unit_price{i}, @time_start{i}, @time_end{i}, @max_hour{i},@total_amount{i},@start_date{i},@end_date{i} ,
                                            @tenant_id,@member_id{i},@branch_id, @employee_id, @user_id,@is_mon{i},@is_tus{i},@is_wed{i},@is_thurs{i},@is_fri{i},@is_sat{i},@is_sun{i}, 
                                            @is_month, @is_day,@is_event,@is_cycle,@is_fixed, @booking_type,@quantity_ticket_max{i}, @quantity_ticket_min{i},@revenue_max{i},@label,@level,@quantity_ticket{i},@discount{i}, @discount_type{i}, @tax_id{i}, @tax_amount{i} , @is_app{i} , @payment_status_app{i}, @is_discount_area{i}, @transfer_id{i});");
                            //uint? quantity_tket_max = item.line_id != null && item.line_id!=0 ? (uint)bookingScheduleDto.quantity_ticket_max : null;
                            int? quantityTicketMax = (item.line_id != null && item.line_id != 0)
                            ? bookingScheduleDto.quantity_ticket_max
                            : null;
                            parameters.Add("code", item.code);
                            parameters.Add($"parent_id{i}", item.parent_id);
                            parameters.Add($"order_id", item.order_id);
                            parameters.Add($"line_id{i}", item.line_id);
                            parameters.Add($"unit_price{i}", item.unit_price);
                            parameters.Add($"time_start{i}", item.time_start);
                            parameters.Add($"time_end{i}", item.time_end);
                            parameters.Add($"max_hour{i}", item.max_hour);
                            parameters.Add($"start_date{i}", item.start_date);
                            parameters.Add($"end_date{i}", item.end_date);
                            parameters.Add($"tenant_id", item.tenant_id);
                            parameters.Add($"user_id", item.user_id);
                            parameters.Add($"member_id{i}", item.member_id);
                            parameters.Add($"branch_id", item.branch_id);
                            parameters.Add($"employee_id", item.employee_id);
                            parameters.Add($"total_amount{i}", item.total_amount);
                            parameters.Add($"is_mon{i}", item.is_mon);
                            parameters.Add($"is_tus{i}", item.is_tus);
                            parameters.Add($"is_wed{i}", item.is_wed);
                            parameters.Add($"is_thurs{i}", item.is_thurs);
                            parameters.Add($"is_fri{i}", item.is_fri);
                            parameters.Add($"is_sat{i}", item.is_sat);
                            parameters.Add($"is_sun{i}", item.is_sun);
                            parameters.Add($"is_day", item.is_day);
                            parameters.Add($"is_month", item.is_month);
                            parameters.Add($"is_event", item.is_event);
                            parameters.Add($"is_cycle", item.is_cycle);
                            parameters.Add($"is_fixed", item.is_fixed);
                            parameters.Add($"booking_type", item.booking_type);
                            parameters.Add($"quantity_ticket_max{i}", bookingScheduleDto.quantity_ticket_max);
                            parameters.Add($"quantity_ticket_min{i}", bookingScheduleDto.quantity_ticket_min);
                            parameters.Add($"revenue_max{i}", bookingScheduleDto.revenue_max);
                            parameters.Add($"quantity_ticket{i}", item.quantity_ticket);
                            parameters.Add($"label", item.label);
                            parameters.Add($"level", item.level);
                            parameters.Add($"discount{i}", item.discount);
                            parameters.Add($"discount_type{i}", item.discount_type);
                            parameters.Add($"tax_id{i}", item.tax_id);
                            parameters.Add($"tax_amount{i}", item.tax_amount);
                            parameters.Add($"is_app{i}", item.is_app);
                            parameters.Add($"payment_status_app{i}", item.payment_status_app);
                            parameters.Add($"is_discount_area{i}", item.is_discount_area);
                            parameters.Add($"transfer_id{i}", item.transfer_id);

                            i++;
                        }

                        await _dbConnection.ExecuteAsync(sqlBuilder.ToString(), parameters, transaction);

                        // Commit giao dịch nếu mọi thứ thành công
                        transaction.Commit();
                        _dbConnection.Close();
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
                            request = moveScheduleReqDto,
                            data = new List<object>()
                        });
                    }

                }

                return JsonSerializer.Serialize(new
                {
                    meta = metaResponse,
                    request = moveScheduleReqDto,
                    data = bookingScheduleDto
                });
            }
            catch (Exception ex)
            {
                // Gán giá trị cho metaResponse
                metaResponse.status_code = 1;
                metaResponse.message = ex.Message;

                var errorResult = new
                {
                    meta = metaResponse,
                    request = moveScheduleReqDto,
                    data = new List<object>()
                };

                return JsonSerializer.Serialize(errorResult);
            }
            throw new NotImplementedException();
        }

        #endregion


        #region booking day schedule
        public async Task<string> FlexibleBookingScheduleAsync(BookingScheduleDto flexibleBookingDayScheduleDto, CancellationToken cancellation)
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
                    flexibleBookingDayScheduleDto.tenant_id = string.IsNullOrEmpty(header.TenantId) != true ? uint.Parse(header.TenantId) : null;
                    flexibleBookingDayScheduleDto.user_id = string.IsNullOrEmpty(header.UserId) != true ? uint.Parse(header.UserId) : null;
                }
                // xu ly du lieu
                if (string.IsNullOrEmpty(flexibleBookingDayScheduleDto.time_start) || flexibleBookingDayScheduleDto.time_start == "string")
                {
                    flexibleBookingDayScheduleDto.time_start = DateTime.Now.ToString("HH:mm:ss");
                }
                if (flexibleBookingDayScheduleDto.max_hour > 0 && flexibleBookingDayScheduleDto.max_hour != null)
                {
                    // Parse time_start sang TimeSpan
                    var timeStart = TimeSpan.Parse(flexibleBookingDayScheduleDto.time_start);

                    // Cộng thêm max_hour (double?) thành TimeSpan giờ
                    var timeEnd = timeStart + TimeSpan.FromHours((double)flexibleBookingDayScheduleDto.max_hour);
                    // Gán lại time_end thành string "HH:mm:ss"
                    flexibleBookingDayScheduleDto.time_end = timeEnd.ToString(@"hh\:mm\:ss");
                }
                if (string.IsNullOrEmpty(flexibleBookingDayScheduleDto.start_date) || flexibleBookingDayScheduleDto.start_date == "string")
                {
                    flexibleBookingDayScheduleDto.start_date = DateTime.Today.ToString("yyyy-MM-dd") + " " + flexibleBookingDayScheduleDto.time_start;
                }
                else
                {
                    flexibleBookingDayScheduleDto.start_date += " " + flexibleBookingDayScheduleDto.time_start;
                }


                if (string.IsNullOrEmpty(flexibleBookingDayScheduleDto.end_date) || flexibleBookingDayScheduleDto.end_date == "string")
                {
                    flexibleBookingDayScheduleDto.end_date = DateTime.Parse(flexibleBookingDayScheduleDto.start_date).ToString("yyyy-MM-dd") + " " + flexibleBookingDayScheduleDto.time_end;
                }
                flexibleBookingDayScheduleDto.is_day = 1;
                flexibleBookingDayScheduleDto.booking_type = "flexible_day_booking";
                DateTimeHelper.GetDayOfWeek(flexibleBookingDayScheduleDto);
                if ((flexibleBookingDayScheduleDto.detail == null || !flexibleBookingDayScheduleDto.detail.Any()) && flexibleBookingDayScheduleDto.line_ids != null)
                {
                    flexibleBookingDayScheduleDto.detail = flexibleBookingDayScheduleDto.line_ids.Select(id => new VisualDayScheduleDetailDto
                    {
                        line_id = id
                    }).ToList();
                }

                foreach (var item in flexibleBookingDayScheduleDto.detail)
                {
                    _mapper.Map(flexibleBookingDayScheduleDto, item);

                }
                flexibleBookingDayScheduleDto.end_date = DateTime.Parse(flexibleBookingDayScheduleDto.end_date).ToString("yyyy-MM-dd") + " 23:59:59";
                flexibleBookingDayScheduleDto.start_date = DateTime.Parse(flexibleBookingDayScheduleDto.start_date).ToString("yyyy-MM-dd") + " 00:00:00";
                flexibleBookingDayScheduleDto.time_end = null;
                flexibleBookingDayScheduleDto.time_start = null;
                // kiem tra ngay xem co bi trung hay khong
                var checkConflict = await CheckConflictDayBooking.CheckAsync(flexibleBookingDayScheduleDto, _dbConnection);
                if (checkConflict != "ok")
                {
                    return checkConflict;
                }
                if (flexibleBookingDayScheduleDto.member_id == null && !string.IsNullOrEmpty(flexibleBookingDayScheduleDto.member_name))
                {
                    var memberId = await SaveNewMember.SaveNewMemberAsync(flexibleBookingDayScheduleDto, _dbConnection);
                    if (memberId != null) flexibleBookingDayScheduleDto.member_id = memberId;

                }
                // tinh toan gia tien

                var (resultDto, errorMessage) = await BookingPriceCalculator.CalculateAsync(flexibleBookingDayScheduleDto, _dbConnection);

                if (resultDto != null)
                {
                    var result = await SaveBookingSchedulePitch.SaveScheduleAsync(resultDto, _dbConnection);
                    return result;
                }
                return errorMessage;

                //return JsonSerializer.Serialize(new
                //{
                //    meta = metaResponse,
                //    data = flexibleBookingDayScheduleDto
                //});


                //List<int> LineId = new List<int>
                //{
                //    (int)flexibleBookingDayScheduleDto.line_id
                //};


                //if (flexibleBookingDayScheduleDto == null || flexibleBookingDayScheduleDto.unit_price == 0)
                //{
                //    var rawPrices = await TablePricePitch.GetTablePricePitchSql(LineId, _dbConnection);
                //    var matched = rawPrices.FirstOrDefault(x => x.line_id == flexibleBookingDayScheduleDto.line_id);
                //    if (matched != null)
                //    {
                //        flexibleBookingDayScheduleDto.unit_price = (decimal)matched.total_price;
                //    }
                //}
                //flexibleBookingDayScheduleDto.total_amount += flexibleBookingDayScheduleDto.unit_price * flexibleBookingDayScheduleDto.max_hour;






                //string BookingScheduleQuery = @"select bp.id,bp.line_id, bp.start_date, bp.end_date, bp.parent_id, bp.time_start ,bp.time_end
                //                            from booking_pitches bp
                //                            where bp.start_date >= @StartDate and bp.end_date <= @EndDate and bp.tenant_id = @TenantId 
                //                            and (bp.parent_id is not null or bp.booking_type ='flexible_day_booking') ";

                //var parameters = new DynamicParameters();
                //parameters.Add("@StartDate", $"{flexibleBookingDayScheduleDto.start_date}");
                //parameters.Add("@EndDate", $"{flexibleBookingDayScheduleDto.end_date}");
                //parameters.Add("@TenantId", string.IsNullOrEmpty(header.TenantId) == true ? 1 : header.TenantId); // Giả sử tenant_id là 1, có thể thay đổi theo yêu cầu

                //var bookingDaySchedule = await _dbConnection.QueryAsync<VisualDayResDto>(BookingScheduleQuery, parameters);
                //var overlappedDetails = new List<object>();



                //var conflict = bookingDaySchedule.FirstOrDefault(db =>
                //    db.line_id == flexibleBookingDayScheduleDto.line_id &&
                //    db.start_date < DateTime.Parse(flexibleBookingDayScheduleDto.end_date) &&
                //    db.end_date >= DateTime.Parse(flexibleBookingDayScheduleDto.start_date)
                //);

                //if (conflict != null)
                //{
                //    overlappedDetails.Add(new
                //    {
                //        line_id = flexibleBookingDayScheduleDto.line_id,
                //        detail_start = flexibleBookingDayScheduleDto.start_date,
                //        detail_end = flexibleBookingDayScheduleDto.end_date,
                //        db_start = conflict.start_date,
                //        db_end = conflict.end_date,
                //    });
                //}

                //if (overlappedDetails.Any())
                //{
                //    // Trả về hoặc throw exception
                //    // Gán giá trị cho metaResponse
                //    metaResponse.status_code = 1;
                //    metaResponse.message = "Có lịch bị trùng";
                //    return JsonSerializer.Serialize(new
                //    {
                //        meta = metaResponse,
                //        data = overlappedDetails
                //    });
                //}

                //var result = await SaveBookingSchedulePitch.SaveScheduleAsync(flexibleBookingDayScheduleDto, _dbConnection);
                //return result;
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
            throw new NotImplementedException();
        }
        public async Task<string> QuickBookingDayScheduleAsync(BookingScheduleDto QuickBookingDayDto, CancellationToken cancellation)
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
                        metaResponse.message = string.IsNullOrEmpty(header.TenantId) == true ? "tenant_Id is required." : "" +
                                               string.IsNullOrEmpty(header.UserId) == true ? " user_Id is required." : "";

                        return JsonSerializer.Serialize(new
                        {

                            meta = metaResponse,
                            data = new List<object>()
                        });
                    }
                }
                else
                {
                    QuickBookingDayDto.tenant_id = string.IsNullOrEmpty(header.TenantId) != true ? uint.Parse(header.TenantId) : null;
                    QuickBookingDayDto.user_id = string.IsNullOrEmpty(header.UserId) != true ? uint.Parse(header.UserId) : null;
                }

                // xu ly du lieu
                string start_date = "";
                if (string.IsNullOrEmpty(QuickBookingDayDto.time_start) || QuickBookingDayDto.time_start == "string")
                {
                    QuickBookingDayDto.time_start = DateTime.Now.ToString("HH:mm:ss");
                }
                if (string.IsNullOrEmpty(QuickBookingDayDto.time_end) || QuickBookingDayDto.time_end == "string")
                {
                    QuickBookingDayDto.time_end = DateTime.Now.AddHours(1).ToString("HH:mm:ss");
                }
                if (!string.IsNullOrEmpty(QuickBookingDayDto.start_date) && QuickBookingDayDto.start_date != "string")
                {
                    start_date = QuickBookingDayDto.start_date;
                    QuickBookingDayDto.start_date += " " + QuickBookingDayDto.time_start;
                }

                if (!string.IsNullOrEmpty(QuickBookingDayDto.end_date) && QuickBookingDayDto.end_date != "string")
                {
                    QuickBookingDayDto.end_date += " " + QuickBookingDayDto.time_end;
                }

                if (string.IsNullOrEmpty(QuickBookingDayDto.start_date) || QuickBookingDayDto.start_date == "string")
                {
                    start_date = DateTime.Today.ToString("yyyy-MM-dd");
                    QuickBookingDayDto.start_date = DateTime.Today.ToString("yyyy-MM-dd") + " " + QuickBookingDayDto.time_start;
                }

                if (string.IsNullOrEmpty(QuickBookingDayDto.end_date) || QuickBookingDayDto.end_date == "string")
                {
                    QuickBookingDayDto.end_date = start_date + " " + QuickBookingDayDto.time_end;
                }

                QuickBookingDayDto.is_day = 1;
                QuickBookingDayDto.booking_type = "quick_day_booking";

                if ((QuickBookingDayDto.detail == null || !QuickBookingDayDto.detail.Any()) && QuickBookingDayDto.line_ids != null)
                {
                    QuickBookingDayDto.detail = QuickBookingDayDto.line_ids.Select(id => new VisualDayScheduleDetailDto
                    {
                        line_id = id
                    }).ToList();
                }
                DateTimeHelper.GetDayOfWeek(QuickBookingDayDto);
                foreach (var item in QuickBookingDayDto.detail)
                {
                    _mapper.Map(QuickBookingDayDto, item);

                }
                QuickBookingDayDto.end_date = DateTime.Parse(QuickBookingDayDto.end_date).ToString("yyyy-MM-dd") + " 23:59:59";
                QuickBookingDayDto.start_date = DateTime.Parse(QuickBookingDayDto.start_date).ToString("yyyy-MM-dd") + " 00:00:00";
                QuickBookingDayDto.time_end = null;
                QuickBookingDayDto.time_start = null;
                // kiem tra ngay xem co bi trung hay khong
                var checkConflict = await CheckConflictDayBooking.CheckAsync(QuickBookingDayDto, _dbConnection);
                if (checkConflict != "ok")
                {
                    return checkConflict;
                }
                if (QuickBookingDayDto.member_id == null && !string.IsNullOrEmpty(QuickBookingDayDto.member_name))
                {
                    var memberId = await SaveNewMember.SaveNewMemberAsync(QuickBookingDayDto, _dbConnection);
                    if (memberId != null) QuickBookingDayDto.member_id = memberId;

                }
                // tinh toan gia tien
                var (resultDto, errorMessage) = await BookingPriceCalculator.CalculateAsync(QuickBookingDayDto, _dbConnection);

                if (resultDto != null)
                {

                    //return JsonSerializer.Serialize(new { data= resultDto });
                    var result = await SaveBookingSchedulePitch.SaveScheduleAsync(resultDto, _dbConnection);
                    return result;
                }
                return errorMessage;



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
            throw new NotImplementedException();
        }
        public async Task<string> VisualDayBookingScheduleAsync(BookingScheduleDto visualDayScheduleDto, CancellationToken cancellation)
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
                        metaResponse.message = string.IsNullOrEmpty(header.TenantId) == true ? "tenant_Id is required." : "" +
                                               string.IsNullOrEmpty(header.UserId) == true ? " user_Id is required." : "";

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
                    visualDayScheduleDto.user_id = string.IsNullOrEmpty(header.UserId) != true ? uint.Parse(header.UserId) : null;
                }
                // xu ly du lieu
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
                DateTimeHelper.GetDayOfWeek(visualDayScheduleDto);

                // kiem tra ngay xem co bi trung hay khong
                var checkConflict = await CheckConflictDayBooking.CheckAsync(visualDayScheduleDto, _dbConnection);
                if (checkConflict != "ok")
                {
                    return checkConflict;
                }
                if (visualDayScheduleDto.member_id == null && !string.IsNullOrEmpty(visualDayScheduleDto.member_name))
                {
                    var memberId = await SaveNewMember.SaveNewMemberAsync(visualDayScheduleDto, _dbConnection);
                    if (memberId != null) visualDayScheduleDto.member_id = memberId;
                    else
                    {
                        metaResponse.status_code = 1;
                        metaResponse.message = "Không thể lưu khách hàng mới";
                        return JsonSerializer.Serialize(new { meta = metaResponse, data = new List<object>() });
                    }

                }
                // tinh toan gia tien
                var (resultDto, errorMessage) = await BookingPriceCalculator.CalculateAsync(visualDayScheduleDto, _dbConnection);

                //var lineIds = visualDayScheduleDto.detail
                //              .Where(x => x.line_id.HasValue)
                //              .Select(x => (int)x.line_id.Value)
                //              .ToList();
                //string pricesQuery = @"select bpp.id, bpp.name,bpp.price,bpp.time_from,bpp.time_to, bpp.is_mon,bpp.is_tus,bpp.is_wed ,bpp.is_thurs,
                //                    bpp.is_fri ,bpp.is_sat , bpp.is_sun , bpp.category_id , ll.id as line_id from  booking_pitch_prices bpp 
                //                    join categories c on c.id=bpp.category_id
                //                    join line_list ll on ll.category_id =c.id
                //                    where c.category_type ='group_pitch' and ll.id IN @lineIds";

                //var rawPrices = await _dbConnection.QueryAsync(pricesQuery, new { lineIds });

                //DateTimeHelper.GetDayOfWeek(visualDayScheduleDto);
                //decimal totalAmount=0;
                //foreach (var item in visualDayScheduleDto.detail)
                //{
                //    if (string.IsNullOrEmpty(item.start_date) || item.start_date == "string")
                //    {
                //        metaResponse.status_code = 1;
                //        metaResponse.message = "Chưa có thời gian bắt đầu";
                //        return JsonSerializer.Serialize(new { meta = metaResponse, data = new List<object>() });
                //    }
                //    if (string.IsNullOrEmpty(item.end_date) || item.end_date == "string")
                //    {
                //        metaResponse.status_code = 1;
                //        metaResponse.message = "Chưa có thời gian kết thúc";
                //        return JsonSerializer.Serialize(new { meta = metaResponse, data = new List<object>() });
                //    }
                //    item.time_end = DateTimeHelper.GetTime(item.end_date)?.ToString(@"hh\:mm\:ss");
                //    item.time_start = DateTimeHelper.GetTime(item.start_date)?.ToString(@"hh\:mm\:ss");
                //    if (item.time_start != null && item.time_end != null)
                //    {
                //        var duration = DateTime.Parse(item.end_date) - DateTime.Parse(item.start_date);
                //        item.max_hour = (decimal)Math.Round(duration.TotalHours, 1);
                //    }
                //    var start = DateTime.Parse(item.start_date);
                //    var end = DateTime.Parse(item.end_date);
                //    decimal totalAmountDetail = 0;

                //    while (start < end)
                //    {
                //        // Nếu còn đủ 1 tiếng thì lấy 1 tiếng, không thì lấy phần còn lại
                //        var next = start.AddHours(1);
                //        if (next > end) next = end;

                //        var slotStart = start.TimeOfDay;
                //        var slotEnd = next.TimeOfDay;
                //        var day = start.DayOfWeek;

                //        // So sánh với bảng giá (rawPrices) theo line_id và khoảng giờ
                //        var matchedPrice = rawPrices.FirstOrDefault(p =>
                //            p.line_id == item.line_id &&
                //            p.time_from <= slotStart &&
                //            p.time_to >= slotEnd &&
                //            (
                //                (item.is_mon == p.is_mon) ||
                //                (item.is_tus == p.is_tus) ||
                //                (item.is_wed == p.is_wed) ||
                //                (item.is_thurs == p.is_thurs) ||
                //                (item.is_fri == p.is_fri) ||
                //                (item.is_sat == p.is_sat) ||
                //                (item.is_sun == p.is_sun)
                //            )
                //        );

                //        if (matchedPrice != null)
                //        {
                //            decimal hourDiff =(decimal)(next - start).TotalHours; // 1 hoặc 0.5
                //            item.total_amount += (decimal)(matchedPrice.price * hourDiff);
                //        }

                //        start = next;
                //    }
                //        totalAmount += (decimal)item.total_amount;

                //}
                //if (visualDayScheduleDto.total_amount == null || visualDayScheduleDto.total_amount == 0)
                //{
                //    visualDayScheduleDto.total_amount = totalAmount;
                //    visualDayScheduleDto.final_total_amount= totalAmount - visualDayScheduleDto.deposit_amount;
                //}
                //if(visualDayScheduleDto.discount !=0 && visualDayScheduleDto.discount != null && !string.IsNullOrEmpty(visualDayScheduleDto.discount_type) && visualDayScheduleDto.discount_type!= "string" )
                //{
                //    if(visualDayScheduleDto.discount_type == "percent")
                //    {
                //        visualDayScheduleDto.final_total_amount =visualDayScheduleDto.total_amount- (visualDayScheduleDto.total_amount * (decimal)visualDayScheduleDto.discount / 100) - visualDayScheduleDto.deposit_amount;
                //    }
                //    else if (visualDayScheduleDto.discount_type == "fixed")
                //    {
                //        visualDayScheduleDto.final_total_amount = visualDayScheduleDto.total_amount - (decimal)visualDayScheduleDto.discount - visualDayScheduleDto.deposit_amount;
                //    }
                //}

                if (resultDto != null)
                {

                    var result = await SaveBookingSchedulePitch.SaveScheduleAsync(resultDto, _dbConnection);
                    return result;
                }
                return errorMessage;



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
        public async Task<string> UpdateVisualDayBookingScheduleAsync(BookingScheduleDto request, CancellationToken cancellation)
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
                        metaResponse.message = string.IsNullOrEmpty(header.TenantId) == true ? "tenant_Id is required." : "" +
                                               string.IsNullOrEmpty(header.UserId) == true ? " user_Id is required." : "";

                        return JsonSerializer.Serialize(new
                        {

                            meta = metaResponse,
                            data = new List<object>()
                        });
                    }
                }
                else
                {
                    request.tenant_id = string.IsNullOrEmpty(header.TenantId) != true ? uint.Parse(header.TenantId) : null;
                    request.user_id = string.IsNullOrEmpty(header.UserId) != true ? uint.Parse(header.UserId) : null;
                }
                // xu ly du lieu
                if (!string.IsNullOrEmpty(request.start_date) && request.start_date != "string")
                {
                    request.start_date += " 00:00:00";
                }

                if (!string.IsNullOrEmpty(request.end_date) && request.end_date != "string")
                {
                    request.end_date += " 23:59:59";
                }

                if (string.IsNullOrEmpty(request.start_date) || request.start_date == "string")
                {
                    request.start_date = DateTime.Today.ToString("yyyy-MM-dd") + " 00:00:00";
                }

                if (string.IsNullOrEmpty(request.end_date) || request.end_date == "string")
                {
                    request.end_date = DateTime.Today.ToString("yyyy-MM-dd") + " 23:59:59";
                }
                request.is_day = 1;
                request.booking_type = "visual_day_booking";
                DateTimeHelper.GetDayOfWeek(request);
                // kiem tra ngay xem co bi trung hay khong
                var checkConflict = await CheckConflictDayBooking.CheckAsync(request, _dbConnection);
                if (checkConflict != "ok")
                {
                    return checkConflict;
                }
                if ((request.member_id == null || request.member_id == 0) && !string.IsNullOrEmpty(request.member_name))
                {
                    var memberId = await SaveNewMember.SaveNewMemberAsync(request, _dbConnection);
                    if (memberId != null) request.member_id = memberId;
                    else
                    {
                        metaResponse.status_code = 1;
                        metaResponse.message = "Không thể lưu khách hàng mới";
                        return JsonSerializer.Serialize(new { meta = metaResponse, data = new List<object>() });
                    }

                }
                //if ((resultDto.member_id != null || resultDto.member_id != 0) && !string.IsNullOrEmpty(resultDto.tel))
                //{
                //    var memberId = await SaveNewMember.UpdateMemberAsync(resultDto, _dbConnection);

                //    if (memberId == null || memberId != resultDto.member_id)
                //    {
                //        metaResponse.status_code = 1;
                //        metaResponse.message = "Không thể cập nhật khách hàng";
                //        return JsonSerializer.Serialize(new { meta = metaResponse, data = new List<object>() });
                //    }
                //}
                // tinh toan gia tien
                var (resultDto, errorMessage) = await BookingPriceCalculator.CalculateAsync(request, _dbConnection);



                if (resultDto != null)
                {

                    //return JsonSerializer.Serialize(new { data = resultDto });
                    var result = await SaveBookingSchedulePitch.SaveScheduleAsync(resultDto, _dbConnection);
                    return result;
                }
                return errorMessage;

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
            throw new NotImplementedException();
        }
        public async Task<string> UpdateFlexibleBookingScheduleAsync(BookingScheduleDto request, CancellationToken cancellation)
        {
            MetaRespones metaResponse = new MetaRespones();
            try
            {    // Lấy giá trị header
                var header = GetValueHeader.GetData(_httpContextAccessor.HttpContext.Request);
                // Kiểm tra xem header có null hay không
                if (string.IsNullOrEmpty(header.TenantId) || string.IsNullOrEmpty(header.UserId))
                {
                    bool isLocalhost = _httpContextAccessor.HttpContext.Request.Host.Host.Contains("localhost");
                    if (!isLocalhost)
                    {
                        metaResponse.status_code = 1;
                        metaResponse.message = string.IsNullOrEmpty(header.TenantId) == true ? "tenant_Id is required." : "" +
                                               string.IsNullOrEmpty(header.UserId) == true ? " user_Id is required." : "";

                        return JsonSerializer.Serialize(new
                        {

                            meta = metaResponse,
                            data = new List<object>()
                        });
                    }
                }
                else
                {
                    request.tenant_id = string.IsNullOrEmpty(header.TenantId) != true ? uint.Parse(header.TenantId) : null;
                    request.user_id = string.IsNullOrEmpty(header.UserId) != true ? uint.Parse(header.UserId) : null;
                }
                // xu ly du lieu
                if (string.IsNullOrEmpty(request.time_start) || request.time_start == "string")
                {
                    request.time_start = DateTime.Now.ToString("HH:mm:ss");
                }
                if (request.max_hour > 0 && request.max_hour != null)
                {
                    // Parse time_start sang TimeSpan
                    var timeStart = TimeSpan.Parse(request.time_start);

                    // Cộng thêm max_hour (double?) thành TimeSpan giờ
                    var timeEnd = timeStart + TimeSpan.FromHours((double)request.max_hour);
                    // Gán lại time_end thành string "HH:mm:ss"
                    request.time_end = timeEnd.ToString(@"hh\:mm\:ss");
                }
                if (string.IsNullOrEmpty(request.start_date) || request.start_date == "string")
                {
                    request.start_date = DateTime.Today.ToString("yyyy-MM-dd") + " " + request.time_start;
                }
                else
                {
                    request.start_date += " " + request.time_start;
                }


                if (string.IsNullOrEmpty(request.end_date) || request.end_date == "string")
                {
                    request.end_date = DateTime.Parse(request.start_date).ToString("yyyy-MM-dd") + " " + request.time_end;
                }
                request.is_day = 1;
                request.booking_type = "flexible_day_booking";
                DateTimeHelper.GetDayOfWeek(request);
                if ((request.detail == null || !request.detail.Any()) && request.line_ids != null)
                {
                    request.detail = request.line_ids.Select(id => new VisualDayScheduleDetailDto
                    {
                        line_id = id
                    }).ToList();
                }

                foreach (var item in request.detail)
                {
                    _mapper.Map(request, item);

                }
                request.end_date = DateTime.Parse(request.end_date).ToString("yyyy-MM-dd") + " 23:59:59";
                request.start_date = DateTime.Parse(request.start_date).ToString("yyyy-MM-dd") + " 00:00:00";
                request.time_end = null;
                request.time_start = null;
                // kiem tra ngay xem co bi trung hay khong
                var checkConflict = await CheckConflictDayBooking.CheckAsync(request, _dbConnection);
                if (checkConflict != "ok")
                {
                    return checkConflict;
                }
                if ((request.member_id == null || request.member_id == 0) && !string.IsNullOrEmpty(request.member_name))
                {
                    var memberId = await SaveNewMember.SaveNewMemberAsync(request, _dbConnection);
                    if (memberId != null) request.member_id = memberId;
                    else
                    {
                        metaResponse.status_code = 1;
                        metaResponse.message = "Không thể lưu khách hàng mới";
                        return JsonSerializer.Serialize(new { meta = metaResponse, data = new List<object>() });
                    }

                }
                //if ((resultDto.member_id != null || resultDto.member_id != 0) && !string.IsNullOrEmpty(resultDto.tel))
                //{
                //    var memberId = await SaveNewMember.UpdateMemberAsync(resultDto, _dbConnection);

                //    if (memberId == null || memberId != resultDto.member_id)
                //    {
                //        metaResponse.status_code = 1;
                //        metaResponse.message = "Không thể cập nhật khách hàng";
                //        return JsonSerializer.Serialize(new { meta = metaResponse, data = new List<object>() });
                //    }
                //}
                // tinh toan gia tien
                var (resultDto, errorMessage) = await BookingPriceCalculator.CalculateAsync(request, _dbConnection);

                if (resultDto != null)
                {


                    var result = await SaveBookingSchedulePitch.SaveScheduleAsync(resultDto, _dbConnection);
                    return result;
                }
                return errorMessage;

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
            throw new NotImplementedException();
        }
        public async Task<string> UpdateQuickBookingDayScheduleAsync(BookingScheduleDto QuickBookingDayDto, CancellationToken cancellation)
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
                        metaResponse.message = string.IsNullOrEmpty(header.TenantId) == true ? "tenant_Id is required." : "" +
                                               string.IsNullOrEmpty(header.UserId) == true ? " user_Id is required." : "";

                        return JsonSerializer.Serialize(new
                        {

                            meta = metaResponse,
                            data = new List<object>()
                        });
                    }
                }
                else
                {
                    QuickBookingDayDto.tenant_id = string.IsNullOrEmpty(header.TenantId) != true ? uint.Parse(header.TenantId) : null;
                    QuickBookingDayDto.user_id = string.IsNullOrEmpty(header.UserId) != true ? uint.Parse(header.UserId) : null;
                }

                // xu ly du lieu
                string start_date = "";
                if (string.IsNullOrEmpty(QuickBookingDayDto.time_start) || QuickBookingDayDto.time_start == "string")
                {
                    QuickBookingDayDto.time_start = DateTime.Now.ToString("HH:mm:ss");
                }
                if (string.IsNullOrEmpty(QuickBookingDayDto.time_end) || QuickBookingDayDto.time_end == "string")
                {
                    QuickBookingDayDto.time_end = DateTime.Now.AddHours(1).ToString("HH:mm:ss");
                }
                if (!string.IsNullOrEmpty(QuickBookingDayDto.start_date) && QuickBookingDayDto.start_date != "string")
                {
                    start_date = QuickBookingDayDto.start_date;
                    QuickBookingDayDto.start_date += " " + QuickBookingDayDto.time_start;
                }

                if (!string.IsNullOrEmpty(QuickBookingDayDto.end_date) && QuickBookingDayDto.end_date != "string")
                {
                    QuickBookingDayDto.end_date += " " + QuickBookingDayDto.time_end;
                }

                if (string.IsNullOrEmpty(QuickBookingDayDto.start_date) || QuickBookingDayDto.start_date == "string")
                {
                    start_date = DateTime.Today.ToString("yyyy-MM-dd");
                    QuickBookingDayDto.start_date = DateTime.Today.ToString("yyyy-MM-dd") + " " + QuickBookingDayDto.time_start;
                }

                if (string.IsNullOrEmpty(QuickBookingDayDto.end_date) || QuickBookingDayDto.end_date == "string")
                {
                    QuickBookingDayDto.end_date = start_date + " " + QuickBookingDayDto.time_end;
                }

                QuickBookingDayDto.is_day = 1;
                QuickBookingDayDto.booking_type = "quick_day_booking";

                if ((QuickBookingDayDto.detail == null || !QuickBookingDayDto.detail.Any()) && QuickBookingDayDto.line_ids != null)
                {
                    QuickBookingDayDto.detail = QuickBookingDayDto.line_ids.Select(id => new VisualDayScheduleDetailDto
                    {
                        line_id = id
                    }).ToList();
                }
                DateTimeHelper.GetDayOfWeek(QuickBookingDayDto);
                foreach (var item in QuickBookingDayDto.detail)
                {
                    _mapper.Map(QuickBookingDayDto, item);

                }
                QuickBookingDayDto.end_date = DateTime.Parse(QuickBookingDayDto.end_date).ToString("yyyy-MM-dd") + " 23:59:59";
                QuickBookingDayDto.start_date = DateTime.Parse(QuickBookingDayDto.start_date).ToString("yyyy-MM-dd") + " 00:00:00";
                QuickBookingDayDto.time_end = null;
                QuickBookingDayDto.time_start = null;
                // kiem tra ngay xem co bi trung hay khong
                var checkConflict = await CheckConflictDayBooking.CheckAsync(QuickBookingDayDto, _dbConnection);
                if (checkConflict != "ok")
                {
                    return checkConflict;
                }
                if (QuickBookingDayDto.member_id == null && !string.IsNullOrEmpty(QuickBookingDayDto.member_name))
                {
                    var memberId = await SaveNewMember.SaveNewMemberAsync(QuickBookingDayDto, _dbConnection);
                    if (memberId != null) QuickBookingDayDto.member_id = memberId;

                }
                // tinh toan gia tien
                var (resultDto, errorMessage) = await BookingPriceCalculator.CalculateAsync(QuickBookingDayDto, _dbConnection);

                if (resultDto != null)
                {

                    //return JsonSerializer.Serialize(new { data= resultDto });
                    var result = await SaveBookingSchedulePitch.SaveScheduleAsync(resultDto, _dbConnection);
                    return result;
                }
                return errorMessage;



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
            throw new NotImplementedException();
        }
        #endregion

        #region booking schedule event
        public async Task<string> BookingScheduleEventAsync(BookingScheduleDto BookingScheduleEventDto, CancellationToken cancellation)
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
                        metaResponse.message = string.IsNullOrEmpty(header.TenantId) == true ? "tenant_Id is required." : "" +
                                               string.IsNullOrEmpty(header.UserId) == true ? " user_Id is required." : "";

                        return JsonSerializer.Serialize(new
                        {

                            meta = metaResponse,
                            data = new List<object>()
                        });
                    }
                }
                else
                {
                    BookingScheduleEventDto.tenant_id = string.IsNullOrEmpty(header.TenantId) != true ? uint.Parse(header.TenantId) : null;
                    BookingScheduleEventDto.user_id = string.IsNullOrEmpty(header.UserId) != true ? uint.Parse(header.UserId) : null;
                }
                // xu ly du lieu
                string start_date = "";
                //if (string.IsNullOrEmpty(BookingScheduleEventDto.time_start) || BookingScheduleEventDto.time_start == "string")
                //{
                //    BookingScheduleEventDto.time_start = DateTime.Now.ToString("HH:mm:ss");
                //}
                //if (string.IsNullOrEmpty(BookingScheduleEventDto.time_end) || BookingScheduleEventDto.time_end == "string")
                //{
                //    BookingScheduleEventDto.time_end = DateTime.Now.AddHours(1).ToString("HH:mm:ss");
                //}
                //if (!string.IsNullOrEmpty(BookingScheduleEventDto.start_date) && BookingScheduleEventDto.start_date != "string")
                //{
                //    start_date = BookingScheduleEventDto.start_date;
                //    BookingScheduleEventDto.start_date += " " + BookingScheduleEventDto.time_start;
                //}

                //if (!string.IsNullOrEmpty(BookingScheduleEventDto.end_date) && BookingScheduleEventDto.end_date != "string")
                //{
                //    BookingScheduleEventDto.end_date += " " + BookingScheduleEventDto.time_end;
                //}

                //if (string.IsNullOrEmpty(BookingScheduleEventDto.start_date) || BookingScheduleEventDto.start_date == "string")
                //{
                //    start_date = DateTime.Today.ToString("yyyy-MM-dd");
                //    BookingScheduleEventDto.start_date = DateTime.Today.ToString("yyyy-MM-dd") + " " + BookingScheduleEventDto.time_start;
                //}

                //if (string.IsNullOrEmpty(BookingScheduleEventDto.end_date) || BookingScheduleEventDto.end_date == "string")
                //{
                //    BookingScheduleEventDto.end_date = start_date + " " + BookingScheduleEventDto.time_end;
                //}

                if (!string.IsNullOrEmpty(BookingScheduleEventDto.start_date) && BookingScheduleEventDto.start_date != "string")
                {
                    BookingScheduleEventDto.start_date += " 00:00:00";
                }

                if (!string.IsNullOrEmpty(BookingScheduleEventDto.end_date) && BookingScheduleEventDto.end_date != "string")
                {
                    BookingScheduleEventDto.end_date += " 23:59:59";
                }

                if (string.IsNullOrEmpty(BookingScheduleEventDto.start_date) || BookingScheduleEventDto.start_date == "string")
                {
                    BookingScheduleEventDto.start_date = DateTime.Today.ToString("yyyy-MM-dd") + " 00:00:00";
                }

                if (string.IsNullOrEmpty(BookingScheduleEventDto.end_date) || BookingScheduleEventDto.end_date == "string")
                {
                    BookingScheduleEventDto.end_date = DateTime.Today.ToString("yyyy-MM-dd") + " 23:59:59";
                }

                BookingScheduleEventDto.is_event = 1;
                BookingScheduleEventDto.booking_type = "event_booking";
                BookingScheduleEventDto.quantity_ticket_min = BookingScheduleEventDto.quantity_ticket_min ?? 0;
                BookingScheduleEventDto.quantity_ticket_max = BookingScheduleEventDto.quantity_ticket_max ?? 0;

                BookingScheduleEventDto.unit_price = BookingScheduleEventDto.unit_price ?? 0;
                BookingScheduleEventDto.revenue_max = BookingScheduleEventDto.unit_price * BookingScheduleEventDto.quantity_ticket_max;

                //if ((BookingScheduleEventDto.detail == null || !BookingScheduleEventDto.detail.Any()) && BookingScheduleEventDto.line_ids != null)
                //{
                //    BookingScheduleEventDto.detail = BookingScheduleEventDto.line_ids.Select(id => new VisualDayScheduleDetailDto
                //    {
                //        line_id = id
                //    }).ToList();
                //}
                foreach (var item in BookingScheduleEventDto.detail)
                {
                    if (string.IsNullOrEmpty(item.start_date) || item.start_date == "string")
                    {
                        metaResponse.status_code = 1;
                        metaResponse.message = "Chưa có thời gian bắt đầu";
                        return (JsonSerializer.Serialize(new { meta = metaResponse, data = new List<object>() }));
                    }
                    if (string.IsNullOrEmpty(item.end_date) || item.end_date == "string")
                    {
                        metaResponse.status_code = 1;
                        metaResponse.message = "Chưa có thời gian kết thúc";
                        return (JsonSerializer.Serialize(new { meta = metaResponse, data = new List<object>() }));
                    }
                    item.time_end = DateTimeHelper.GetTime(item.end_date)?.ToString(@"hh\:mm\:ss");
                    item.time_start = DateTimeHelper.GetTime(item.start_date)?.ToString(@"hh\:mm\:ss");
                    if (item.time_start != null && item.time_end != null)
                    {
                        var duration = DateTime.Parse(item.end_date) - DateTime.Parse(item.start_date);
                        item.max_hour = (decimal)Math.Round(duration.TotalHours, 1);
                    }
                    item.discount = null;
                    item.discount_type = null;
                    item.unit_price = BookingScheduleEventDto.unit_price;
                    item.tax_id = null;
                    item.tax_amount = null;
                }
                DateTimeHelper.GetDayOfWeek(BookingScheduleEventDto);
                //foreach (var item in BookingScheduleEventDto.detail)
                //{
                //    _mapper.Map(BookingScheduleEventDto, item);

                //}
                //BookingScheduleEventDto.end_date = DateTime.Parse(BookingScheduleEventDto.end_date).ToString("yyyy-MM-dd") + " 23:59:59";
                //BookingScheduleEventDto.start_date = DateTime.Parse(BookingScheduleEventDto.start_date).ToString("yyyy-MM-dd") + " 00:00:00";
                //BookingScheduleEventDto.time_end = null;
                //BookingScheduleEventDto.time_start = null;


                var checkConflict = await CheckConflictDayBooking.CheckAsync(BookingScheduleEventDto, _dbConnection);
                if (checkConflict != "ok")
                {
                    return checkConflict;
                }


                var result = await SaveBookingSchedulePitch.SaveScheduleAsync(BookingScheduleEventDto, _dbConnection);

                return result;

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
            throw new NotImplementedException();
        }
        public async Task<string> AddMemberBookingScheduleEventAsync(BookingScheduleDto addMemberBookingScheduleEventDto, CancellationToken cancellation)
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
                        metaResponse.message = string.IsNullOrEmpty(header.TenantId) == true ? "tenant_Id is required." : "" +
                                               string.IsNullOrEmpty(header.UserId) == true ? " user_Id is required." : "";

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
                    addMemberBookingScheduleEventDto.user_id = string.IsNullOrEmpty(header.UserId) != true ? uint.Parse(header.UserId) : null;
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
                        // Nếu chưa có ID thì tạo mới
                        var saveNewMember = new BookingScheduleDto()
                        {
                            member_id = member.id,
                            member_name = member.member_name,
                            tel = member.tel,
                            member_code = member.member_code,
                        };
                        if (member.id != null && member.id != 0)
                        {
                            // Nếu đã có ID thì dùng luôn

                            memberId = await SaveNewMember.UpdateMemberAsync(saveNewMember, _dbConnection);
                            //member.tel = await _dbConnection.QueryFirstOrDefaultAsync("select tel from members where id = @id",new {id = member.id});
                            //memberId = member.id;
                        }
                        else
                        {

                            memberId = await SaveNewMember.SaveNewMemberAsync(saveNewMember, _dbConnection);
                        }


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
                        if (member.tax_amount == null) member.tax_amount = 0;
                        var final_total_amount = (decimal)rawBookingScheduleEvent.unit_price * (decimal)member.quantity_ticket - discount_unit_price + member.tax_amount;

                        var start_dat1 = rawBookingScheduleEvent.start_date?.ToString("yyyy-MM-dd HH:mm:ss");


                        addMemberBookingScheduleEventDto.detail.Add(new VisualDayScheduleDetailDto()
                        {
                            member_id = memberId,
                            quantity_ticket = member.quantity_ticket,
                            unit_price = rawBookingScheduleEvent?.unit_price,
                            discount_type = !string.IsNullOrEmpty(member.tel) && member.tel != "string" ? member?.discount_type : "fixed",
                            discount = !string.IsNullOrEmpty(member.tel) && member.tel != "string" ? member.discount : 0,
                            final_total_amount = final_total_amount, // rawBookingScheduleEvent.unit_price * member.quantity_ticket - discount_unit_price + member.tax_amount,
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
                            tax_id = member.tax_id,
                            tax_amount = member.tax_amount,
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

                        if (addMemberBookingScheduleEventDto.detail != null && addMemberBookingScheduleEventDto.detail.Count > 0)
                        {
                            int i = 0;
                            foreach (var item in addMemberBookingScheduleEventDto.detail)
                            {
                                var sqlBuilder = new StringBuilder();
                                var parameters = new DynamicParameters();
                                sqlBuilder.Append($@"INSERT INTO booking_pitches
                                        (code,parent_id, unit_price, time_start, time_end, max_hour,start_date,end_date,
                                         tenant_id,member_id,branch_id, employee_id, user_id,is_mon,is_tus, is_wed, is_thurs ,is_fri,is_sat,is_sun,
                                         is_month, is_day, is_event, is_cycle, is_fixed, booking_type,label,level, quantity_ticket, member_payment, final_total_amount, discount_type, discount, tax_id, tax_amount)
                                        VALUES
                                        (@code,@parent_id{i}, @unit_price{i}, @time_start{i}, @time_end{i}, @max_hour{i},@start_date{i},@end_date{i} ,
                                        @tenant_id{i},@member_id{i},@branch_id{i}, @employee_id{i}, @user_id{i},@is_mon{i},@is_tus{i},@is_wed{i},@is_thurs{i},@is_fri{i},@is_sat{i},@is_sun{i}, 
                                        @is_month{i}, @is_day{i},@is_event{i},@is_cycle{i},@is_fixed{i}, @booking_type{i},@label,@level,@quantity_ticket{i},@member_payment{i},@final_total_amount{i},@discount_type{i}, @discount{i}, @tax_id{i}, @tax_amount{i});

                                        SELECT LAST_INSERT_ID() ;");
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
                                parameters.Add($"tax_id{i}", item.tax_id);
                                parameters.Add($"tax_amount{i}", item.tax_amount);

                                var parentId = await _dbConnection.ExecuteScalarAsync<uint>(sqlBuilder.ToString(), parameters, transaction);

                                if (item.member_payment != null & item.member_payment != 0)
                                {
                                    string insertDepositSql = @"INSERT INTO gym_incomes 
                                                    (code, order_date, refer_id, refer_type, payment_type,
                                                     total_money, payment_method, member_id, employee_id,
                                                     tenant_id, created_id, updated_id, branch_id, created_at, updated_at, payment_reason)
                                                    VALUES
                                                    (@code, @order_date, @refer_id, @refer_type, @payment_type,
                                                     @total_money, @payment_method, @member_id, @employee_id,
                                                     @tenant_id, @created_id,@updated_id, @branch_id, NOW(), NOW(),@payment_reason);";
                                    if (string.IsNullOrEmpty(item.payment_reason) || item.payment_reason == "string")
                                    {
                                        item.payment_reason = "Mua vé vào sự kiện đơn:  " + rawBookingScheduleEvent.code;
                                    }
                                    await _dbConnection.ExecuteAsync(insertDepositSql, new
                                    {
                                        code = CodeGenerator.GenerateCode(),
                                        order_date = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
                                        refer_id = parentId,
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
                metaResponse.message = ex.Message;

                var errorResult = new
                {
                    meta = metaResponse,
                    data = new List<object>()
                };

                return JsonSerializer.Serialize(errorResult);
            }
            throw new NotImplementedException();
        }
        public async Task<string> UpdateBookingScheduleEventAsync(BookingScheduleDto updateBookingScheduleEventDto, CancellationToken cancellation)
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
                        metaResponse.message = string.IsNullOrEmpty(header.TenantId) == true ? "tenant_Id is required." : "" +
                                               string.IsNullOrEmpty(header.UserId) == true ? " user_Id is required." : "";

                        return JsonSerializer.Serialize(new
                        {

                            meta = metaResponse,
                            data = new List<object>()
                        });
                    }
                }
                else
                {
                    updateBookingScheduleEventDto.tenant_id = string.IsNullOrEmpty(header.TenantId) != true ? uint.Parse(header.TenantId) : null;
                    updateBookingScheduleEventDto.user_id = string.IsNullOrEmpty(header.UserId) != true ? uint.Parse(header.UserId) : null;
                }

                // xử lý dữ liệu
                string start_date = "";
                //if (string.IsNullOrEmpty(updateBookingScheduleEventDto.time_start) || updateBookingScheduleEventDto.time_start == "string")
                //{
                //    updateBookingScheduleEventDto.time_start = DateTime.Now.ToString("HH:mm:ss");
                //}
                //if (string.IsNullOrEmpty(updateBookingScheduleEventDto.time_end) || updateBookingScheduleEventDto.time_end == "string")
                //{
                //    updateBookingScheduleEventDto.time_end = DateTime.Now.AddHours(1).ToString("HH:mm:ss");
                //}
                //if (!string.IsNullOrEmpty(updateBookingScheduleEventDto.start_date) && updateBookingScheduleEventDto.start_date != "string")
                //{
                //    start_date = updateBookingScheduleEventDto.start_date;
                //    updateBookingScheduleEventDto.start_date += " " + updateBookingScheduleEventDto.time_start;
                //}

                //if (!string.IsNullOrEmpty(updateBookingScheduleEventDto.end_date) && updateBookingScheduleEventDto.end_date != "string")
                //{
                //    updateBookingScheduleEventDto.end_date += " " + updateBookingScheduleEventDto.time_end;
                //}

                //if (string.IsNullOrEmpty(updateBookingScheduleEventDto.start_date) || updateBookingScheduleEventDto.start_date == "string")
                //{
                //    start_date = DateTime.Today.ToString("yyyy-MM-dd");
                //    updateBookingScheduleEventDto.start_date = DateTime.Today.ToString("yyyy-MM-dd") + " " + updateBookingScheduleEventDto.time_start;
                //}

                //if (string.IsNullOrEmpty(updateBookingScheduleEventDto.end_date) || updateBookingScheduleEventDto.end_date == "string")
                //{
                //    updateBookingScheduleEventDto.end_date = start_date + " " + updateBookingScheduleEventDto.time_end;
                //}


                if (!string.IsNullOrEmpty(updateBookingScheduleEventDto.start_date) && updateBookingScheduleEventDto.start_date != "string")
                {
                    updateBookingScheduleEventDto.start_date += " 00:00:00";
                }

                if (!string.IsNullOrEmpty(updateBookingScheduleEventDto.end_date) && updateBookingScheduleEventDto.end_date != "string")
                {
                    updateBookingScheduleEventDto.end_date += " 23:59:59";
                }

                if (string.IsNullOrEmpty(updateBookingScheduleEventDto.start_date) || updateBookingScheduleEventDto.start_date == "string")
                {
                    updateBookingScheduleEventDto.start_date = DateTime.Today.ToString("yyyy-MM-dd") + " 00:00:00";
                }

                if (string.IsNullOrEmpty(updateBookingScheduleEventDto.end_date) || updateBookingScheduleEventDto.end_date == "string")
                {
                    updateBookingScheduleEventDto.end_date = DateTime.Today.ToString("yyyy-MM-dd") + " 23:59:59";
                }
                updateBookingScheduleEventDto.is_event = 1;
                updateBookingScheduleEventDto.booking_type = "event_booking";
                updateBookingScheduleEventDto.quantity_ticket_min = updateBookingScheduleEventDto.quantity_ticket_min ?? 0;
                updateBookingScheduleEventDto.quantity_ticket_max = updateBookingScheduleEventDto.quantity_ticket_max ?? 0;

                updateBookingScheduleEventDto.unit_price = updateBookingScheduleEventDto.unit_price ?? 0;
                updateBookingScheduleEventDto.revenue_max = updateBookingScheduleEventDto.unit_price * updateBookingScheduleEventDto.quantity_ticket_max;

                //if ((updateBookingScheduleEventDto.detail == null || !updateBookingScheduleEventDto.detail.Any()) && updateBookingScheduleEventDto.line_ids != null)
                //{
                //    updateBookingScheduleEventDto.detail = updateBookingScheduleEventDto.line_ids.Select(id => new VisualDayScheduleDetailDto
                //    {
                //        line_id = id
                //    }).ToList();
                //}

                //foreach (var item in updateBookingScheduleEventDto.detail)
                //{
                //    _mapper.Map(updateBookingScheduleEventDto, item);

                //}


                //updateBookingScheduleEventDto.end_date = DateTime.Parse(updateBookingScheduleEventDto.end_date).ToString("yyyy-MM-dd") + " 23:59:59";
                //updateBookingScheduleEventDto.start_date = DateTime.Parse(updateBookingScheduleEventDto.start_date).ToString("yyyy-MM-dd") + " 00:00:00";


                foreach (var item in updateBookingScheduleEventDto.detail)
                {
                    if (string.IsNullOrEmpty(item.start_date) || item.start_date == "string")
                    {
                        metaResponse.status_code = 1;
                        metaResponse.message = "Chưa có thời gian bắt đầu";
                        return (JsonSerializer.Serialize(new { meta = metaResponse, data = new List<object>() }));
                    }
                    if (string.IsNullOrEmpty(item.end_date) || item.end_date == "string")
                    {
                        metaResponse.status_code = 1;
                        metaResponse.message = "Chưa có thời gian kết thúc";
                        return (JsonSerializer.Serialize(new { meta = metaResponse, data = new List<object>() }));
                    }
                    item.time_end = DateTimeHelper.GetTime(item.end_date)?.ToString(@"hh\:mm\:ss");
                    item.time_start = DateTimeHelper.GetTime(item.start_date)?.ToString(@"hh\:mm\:ss");
                    if (item.time_start != null && item.time_end != null)
                    {
                        var duration = DateTime.Parse(item.end_date) - DateTime.Parse(item.start_date);
                        item.max_hour = (decimal)Math.Round(duration.TotalHours, 1);
                    }
                }
                //DateTimeHelper.GetDayOfWeek(updateBookingScheduleEventDto);

                var checkConflict = await CheckConflictDayBooking.CheckAsync(updateBookingScheduleEventDto, _dbConnection);
                if (checkConflict != "ok")
                {
                    return checkConflict;
                }



                // thêm thành viên 
                if (updateBookingScheduleEventDto.member_events != null && updateBookingScheduleEventDto.member_events.Count > 0)
                {
                    foreach (var member in updateBookingScheduleEventDto.member_events)
                    {
                        uint? memberId = member.id;
                        // Nếu chưa có ID thì tạo mới
                        var saveNewMember = new BookingScheduleDto()
                        {
                            member_id = member.id,
                            member_name = member.member_name,
                            tel = member.tel,
                            member_code = member.member_code,
                        };
                        if (member.id == null && member.member_name != "string" && !string.IsNullOrEmpty(member.member_name))
                        {
                            memberId = await SaveNewMember.SaveNewMemberAsync(saveNewMember, _dbConnection);
                        }
                        decimal? discount_unit_price = 0;
                        string discount_type = "fixed";
                        decimal? discount = 0;
                        if (member.id != null && member.id != 0)
                        {
                            var DiscountQuery = @"select mr.discount_type, mr.discount, m.id , mr.id as rank_id  from members m 
                                        join membership_rank mr on mr.id = m.level 
                                        where m.`level`  is not null and m.id = @member_id";
                            var rawDiscount = await _dbConnection.QueryFirstOrDefaultAsync(DiscountQuery, new { member_id = member.id });
                            if (rawDiscount != null)
                            {
                                discount_type = rawDiscount.discount_type;
                                discount = rawDiscount.discount;
                            }
                        }

                        if (!string.IsNullOrEmpty(member.tel) && member.tel != "string")
                        {
                            if (!string.IsNullOrEmpty(discount_type) && discount_type != "string" && discount != null && discount > 0)
                            {
                                if (discount_type == "percent")
                                {
                                    discount_unit_price = (updateBookingScheduleEventDto.unit_price * (decimal)discount / 100);
                                }
                                else if (discount_type == "fixed")
                                {
                                    discount_unit_price = (decimal)discount;
                                }
                            }
                        }
                        if (member.tax_id != null && member.tax_id > 0)
                        {
                            var taxQuery = @"select amount from tax_rates where id = @taxId";
                            var taxRate = await _dbConnection.QueryFirstOrDefaultAsync<decimal>(taxQuery, new { taxId = member.tax_id });

                            member.tax_amount = (updateBookingScheduleEventDto.unit_price * member.quantity_ticket - discount_unit_price) * taxRate / 100;
                        }
                        updateBookingScheduleEventDto.time_end = null;
                        updateBookingScheduleEventDto.time_start = null;
                        // Thêm vào detail dù là đã có hay mới tạo
                        updateBookingScheduleEventDto.detail.Add(new VisualDayScheduleDetailDto()
                        {
                            member_id = memberId,
                            quantity_ticket = member.quantity_ticket,
                            unit_price = updateBookingScheduleEventDto.unit_price,
                            discount_type = discount_type,
                            discount = discount,
                            tax_id = member.tax_id,
                            tax_amount = member.tax_amount,
                            final_total_amount = updateBookingScheduleEventDto.unit_price * member.quantity_ticket - discount_unit_price + member.tax_amount,
                            time_start = updateBookingScheduleEventDto.time_start,
                            time_end = updateBookingScheduleEventDto.time_end,
                            start_date = updateBookingScheduleEventDto.start_date,
                            end_date = updateBookingScheduleEventDto.end_date
                        });
                    }


                }

                //return JsonSerializer.Serialize(new { updateBookingScheduleEventDto });
                //updateBookingScheduleEventDto.time_end = null;
                //updateBookingScheduleEventDto.time_start = null;
                DateTimeHelper.GetDayOfWeek(updateBookingScheduleEventDto);

                var result = await SaveBookingSchedulePitch.SaveScheduleAsync(updateBookingScheduleEventDto, _dbConnection);

                return result;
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
            throw new NotImplementedException();
        }
        public async Task<string> PaymentTicketEventAsync(PaymentTicketEventReqDto request, CancellationToken cancellation)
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
                        metaResponse.message = string.IsNullOrEmpty(header.TenantId) == true ? "tenant_Id is required." : "" +
                                               string.IsNullOrEmpty(header.UserId) == true ? " user_Id is required." : "";
                        return JsonSerializer.Serialize(new
                        {
                            meta = metaResponse,
                            data = new List<object>()
                        });
                    }
                }
                else
                {
                    request.tenant_id = string.IsNullOrEmpty(header.TenantId) != true ? uint.Parse(header.TenantId) : null;
                    request.user_id = string.IsNullOrEmpty(header.UserId) != true ? uint.Parse(header.UserId) : null;
                }
                string ticketInfoQuery = @"select bp.id, bp.code, bp.member_id, bp.member_payment,bp.final_total_amount, bp.parent_id from booking_pitches bp 
                                                where  bp.id =@id";
                var parameters = new DynamicParameters();
                parameters.Add("@id", request.booking_id);
                var rawTicketInfo = await _dbConnection.QueryFirstOrDefaultAsync(ticketInfoQuery, parameters);
                if (rawTicketInfo != null && rawTicketInfo.member_payment < rawTicketInfo.final_total_amount)
                {
                    // Bắt đầu giao dịch
                    if (_dbConnection.State != ConnectionState.Open)
                    {
                        _dbConnection.Open();
                    }
                    using (var transaction = _dbConnection.BeginTransaction())
                    {
                        try
                        {
                            if (request.member_payment > 0)
                            {
                                string insertDepositSql = @"INSERT INTO gym_incomes 
                                                    (code, order_date, refer_id, refer_type, payment_type,
                                                     total_money, payment_method, member_id, employee_id,
                                                     tenant_id, created_id, updated_id, branch_id, created_at, updated_at, payment_reason)
                                                    VALUES
                                                    (@code, @order_date, @refer_id, @refer_type, @payment_type,
                                                     @total_money, @payment_method, @member_id, @employee_id,
                                                     @tenant_id, @created_id,@updated_id, @branch_id, NOW(), NOW(),'Thanh toán vé sự kiện');";

                                await _dbConnection.ExecuteAsync(insertDepositSql, new
                                {
                                    code = CodeGenerator.GenerateCode(),
                                    order_date = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
                                    refer_id = request.booking_id,
                                    refer_type = "booking_pitch",
                                    payment_type = request.payment_type ?? "cash",
                                    total_money = request.member_payment,
                                    payment_method = request.payment_method ?? "debit",
                                    member_id = request.member_id,
                                    tenant_id = request.tenant_id,
                                    created_id = request.user_id,
                                    updated_id = request.user_id,
                                    employee_id = request.employee_id,
                                    branch_id = request.branch_id
                                }, transaction);
                            }

                            // Cập nhật thông tin thanh toán vào bảng booking_pitches
                            string updateBookingScheduleSql = @"UPDATE booking_pitches
                                                 SET member_payment = @member_payment + member_payment
                                                 WHERE id = @id;";
                            await _dbConnection.ExecuteAsync(updateBookingScheduleSql, new
                            {
                                member_payment = request.member_payment,
                                id = request.booking_id
                            }, transaction);

                            // Commit giao dịch nếu mọi thứ thành công
                            transaction.Commit();
                            _dbConnection.Close();
                            if ((decimal)rawTicketInfo.member_payment + request.member_payment >= (decimal)rawTicketInfo.total_final_amount)
                            {
                                metaResponse.message = "Thanh toán thành công, hóa đơn đã thanh toán đủ";
                            }
                            else
                            {
                                metaResponse.message = "Thanh toán thành công, số tiền còn lại: " + (rawTicketInfo.total_final_amount - (rawTicketInfo.member_payment + request.member_payment));
                            }
                            rawTicketInfo.member_payment += request.member_payment;
                            var result = new
                            {
                                meta = metaResponse,
                                data = rawTicketInfo
                            };
                            return JsonSerializer.Serialize(result);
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

                if (rawTicketInfo.member_payment >= rawTicketInfo.final_total_amount)
                {
                    metaResponse.message = "Hóa đơn đã thanh toán đủ";

                }
                return JsonSerializer.Serialize(new
                {
                    meta = metaResponse,
                    data = rawTicketInfo
                });


            }
            catch (Exception ex)
            {
                // Gán giá trị cho metaResponse
                metaResponse.status_code = 1;
                metaResponse.message = ex.Message;
                _dbConnection.Close();
                var errorResult = new
                {
                    meta = metaResponse,
                    data = new List<object>()
                };

                return JsonSerializer.Serialize(errorResult);
            }
            throw new NotImplementedException();
        }


        #endregion

        #region other
        public async Task<string> ViewBookingScheduleAsync(string start_date, string end_date, uint branch_id, CancellationToken cancellation)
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
                        metaResponse.message = string.IsNullOrEmpty(header.TenantId) == true ? "tenant_Id is required." : "" +
                                               string.IsNullOrEmpty(header.UserId) == true ? " user_Id is required." : "";

                        return JsonSerializer.Serialize(new
                        {
                            meta = metaResponse,
                            data = new List<object>()
                        });
                    }
                }
                await CancelBookingScheduleApp.Execute(_dbConnection, start_date, end_date, " and bp.start_date >= @StartDate and bp.end_date <= @EndDate");

                string BookingScheduleQuery = @"with quantity_tickets as (SELECT bp.parent_id, sum(bp.quantity_ticket) as total_quantity_ticket
                                                from booking_pitches bp where bp.booking_type = 'event_booking' and bp.member_id is not NULL group by bp.parent_id ), 
                                                 service_payments as(
                                                  select t.id,t.invoice_no ,t.refer_id, t.final_total , 
                                                COALESCE(sum(case
                                                	when tp.payment_type = 'in_come' then tp.amount
                                                	else 0 - tp.amount
                                                end
                                                ),0) as paid,
                                                t.final_total as service_amount ,bp.id as booking_pitch_id
                                                from transactions t
                                                left join transaction_payments tp on tp.transaction_id  = t.id 
                                                join booking_pitches bp  on ((bp.id = t.refer_id and t.refer_type ='App\\Models\\Booking\\BookingPitch' ) or (t.id = bp.transaction_id )) and t.tenant_id =@TenantId
                                                group by t.id
                                                ),booking_payments as ( select gi.member_id , gi.refer_id , sum(gi.total_money) as member_payment  from gym_incomes  gi 
                                                join booking_pitches bp on bp.id = gi.refer_id and gi.refer_type ='booking_pitch' 
                                                and gi.tenant_id  = @TenantId  GROUP BY gi.member_id , gi.refer_id ) 
                                                ,parent_status as (
                                                select p.id as parent_id,
                                                        case 
	                                                when p.is_cancel= 1 then 'cancel'
                                                    when p.order_id is not null then (select
                                             case 
                                             	when sum(COALESCE(gi.total_money,0)) >= o.total_order then 'paid'
                                             	when sum(COALESCE(gi.total_money,0)) <= 0  then 'unpaid'
                                             	else 'partial'
                                             end as status_order  from  orders o
                                             left join gym_incomes gi on o.id = gi.refer_id 
                                             and gi.refer_type ='GYM_ORDER'
                                             where o.id = p.order_id  
                                             GROUP by o.id)
	                                                when p.is_app = 1 then p.payment_status_app 
	                                                when p.is_event = 1 then (
	                                                case 
	                                                	when COALESCE(p.member_payment,0) >=  p.final_total_amount  and p.member_id  is not null  then 'paid'
                                                    	else 'unpaid'
	                                                end  )
                                                	when s.booking_pitch_id is null then(
	                                                case 
	                                                	when COALESCE(p.final_total_amount ,0) <= COALESCE(bpay.member_payment,0)  and p.parent_id is null then 'paid'
                                                		when (COALESCE(p.final_total_amount ,0) > COALESCE(bpay.member_payment,0) and bpay.member_payment >0) or p.deposit_amount >0  and p.parent_id is null then 'partial'
                                                		when 0 = COALESCE(bpay.member_payment,0)  and p.parent_id is null then 'unpaid'
                                                    	else null
	                                                end)
	                                                else (
	                                                	case 
	                                                	 	when COALESCE(p.final_total_amount,0) <= COALESCE(bpay.member_payment,0)  and p.parent_id is null 
	                                                	 		 and s.booking_pitch_id is not null and s.final_total <= COALESCE(s.paid,0) then 'paid'
	                                                	 	when COALESCE(bpay.member_payment,0) = 0 
	                                                	 	and p.parent_id is null  and s.booking_pitch_id  is not null and  COALESCE(s.paid,0) =0  then 'unpaid'
	                                                	 	else 'partial'
	                                               	    end                                                
	                                                )
                                                end as payment_status
                                                from booking_pitches p
                                                left join service_payments s on s.booking_pitch_id = p.id and p.parent_id is null   and  p.tenant_id =@TenantId 
                                                left join booking_payments bpay on  p.id = bpay.refer_id
                                            )  
                                            select bp.id,bp.line_id ,case
	                                            when bp.is_mon =1 then 'monday'
	                                            when bp.is_tus  =1 then 'tuesday'
	                                            when bp.is_wed  =1 then 'wednesay'
	                                            when bp.is_thurs =1 then 'thursday'
	                                            when bp.is_fri  =1 then 'friday'
	                                            when bp.is_sat =1 then 'saturday'
	                                            when bp.is_sun =1 then 'sunday'
                                            end as day_of_week, bp.start_date, bp.end_date, bp.parent_id, bp.time_start ,bp.time_end, bp.max_hour,
                                            CONCAT(m.first_name ,' ',m.last_name) as member_name, m.tel,
                                            ps.payment_status , bp.booking_type , bp.code, p.label, p.quantity_ticket_max, p.`level`,qt.total_quantity_ticket, p.note
                                            from booking_pitches bp
                                            left join members m on m.id = bp.member_id
                                            left JOIN booking_pitches p ON p.id = bp.parent_id  and p.tenant_id = bp.tenant_id
                                            left join quantity_tickets qt on qt.parent_id  =bp.parent_id
                                            left join parent_status ps on ps.parent_id = bp.parent_id
                                            where bp.start_date >= @StartDate and bp.end_date <= @EndDate and bp.tenant_id = @TenantId and bp.branch_id = @branch_id  
                                            and (bp.parent_id is not null and bp.is_cancel = 0 and bp.line_id is not null ) ";

                string lineListQuery = @"select ll.id, ll.name, ll.category_id from line_list ll 
                                        join categories c on c.id= ll.category_id
                                        where c.category_type ='group_pitch' and ll.tenant_id = @TenantId  and ll.branch_id =@branch_id";

                string tablePriceQuery = @"select bpp.id, bpp.name,bpp.price,bpp.time_from,bpp.time_to, bpp.is_mon,bpp.is_tus,bpp.is_wed ,bpp.is_thurs,
                                        bpp.is_fri ,bpp.is_sat , bpp.is_sun , bpp.category_id from  booking_pitch_prices bpp 
                                        join categories c on c.id=bpp.category_id
                                        where c.category_type ='group_pitch' and bpp.tenant_id = @TenantId  and bpp.branch_id =@branch_id ";

                string categoryQuery = @"select c.id, c.name from categories c where c.category_type ='group_pitch' and c.tenant_id = @TenantId ";

                var parameters = new DynamicParameters();
                parameters.Add("@StartDate", $"{start_date} 00:00:00");
                parameters.Add("@EndDate", $"{end_date} 23:59:59");
                parameters.Add("@TenantId", string.IsNullOrEmpty(header.TenantId) == true ? 1 : header.TenantId); // Giả sử tenant_id là 1, có thể thay đổi theo yêu cầu
                parameters.Add("@branch_id", branch_id);


                // lấy giá trị
                List<VisualDayResDto> visualDayResDto;
                List<LineListResDto> lineListResDto;
                List<CategoryResDto> categoryResDto;
                List<TablePriceResDto> tablePriceResDto;

                var sql = BookingScheduleQuery + ";" + lineListQuery + ";" + tablePriceQuery + "; " + categoryQuery;
                using (var multi = await _dbConnection.QueryMultipleAsync(sql, parameters))
                {
                    visualDayResDto = (await multi.ReadAsync<VisualDayResDto>()).ToList();
                    lineListResDto = (await multi.ReadAsync<LineListResDto>()).ToList();
                    tablePriceResDto = (await multi.ReadAsync<TablePriceResDto>()).ToList();
                    categoryResDto = (await multi.ReadAsync<CategoryResDto>()).ToList();
                }

                foreach (var category in categoryResDto)
                {
                    category.detail_line = lineListResDto
                        .Where(line => line.category_id == category.id)
                        .ToList();
                }


                var result = new
                {
                    meta = new
                    {
                        metaResponse.status_code,
                        metaResponse.message,
                    },
                    data = new
                    {
                        booking_day_schedule = visualDayResDto,
                        table_prices = tablePriceResDto,
                        category_line = categoryResDto
                    }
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
        public async Task<string> CancelBookingScheduleAsync(CancelReqDto cancelReqDto, CancellationToken cancellation)
        {
            MetaRespones metaResponse = new MetaRespones();
            if (_dbConnection.State != ConnectionState.Open)
            {
                _dbConnection.Open();
            }
            using (var transaction = _dbConnection.BeginTransaction())
            {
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
                            metaResponse.message = string.IsNullOrEmpty(header.TenantId) == true ? "tenant_Id is required." : "" +
                                                   string.IsNullOrEmpty(header.UserId) == true ? " user_Id is required." : "";

                            return JsonSerializer.Serialize(new
                            {
                                meta = metaResponse,
                                data = new object()
                            });
                        }

                    }
                    else
                    {
                        cancelReqDto.tenant_id = string.IsNullOrEmpty(header.TenantId) != true ? uint.Parse(header.TenantId) : null;
                        cancelReqDto.user_id = string.IsNullOrEmpty(header.UserId) != true ? uint.Parse(header.UserId) : null;
                    }

                    // Kiểm tra xem deposit_amount có hay khong
                    string bookingScheduleQuery = @" select bp.id, bp.code, bp.deposit_amount, bp.member_payment, bp.final_total_amount, bp.is_cancel, bp.tenant_id, 
                                                bp.user_id, bp.member_id, bp.branch_id, bp.employee_id, bp.order_id
                                                from booking_pitches bp
                                                where bp.parent_id  is null and bp.code = @code ";
                    var rawBookingSchedule = await _dbConnection.QueryFirstOrDefaultAsync<CancelResDto>(bookingScheduleQuery, new { code = cancelReqDto.booking_code }, transaction);
                    if (rawBookingSchedule == null)
                    {
                        metaResponse.status_code = 1;
                        metaResponse.message = "Không tìm thấy lịch đặt với mã code: " + cancelReqDto.booking_code;
                        return JsonSerializer.Serialize(new
                        {
                            meta = metaResponse,
                            data = new List<object>()
                        });
                    }
                    if (rawBookingSchedule.is_cancel == 1)
                    {
                        metaResponse.status_code = 1;
                        metaResponse.message = "Lịch đặt đã được hủy trước đó";
                        return JsonSerializer.Serialize(new
                        {
                            meta = metaResponse,
                            data = new List<object>()
                        });
                    }
                    if (cancelReqDto.is_app == 1)
                    {
                        string updateAppBookingQuery = @" update booking_pitches set is_cancel = 1 ,updated_at = NOW(), payment_status_app='unpaid' 
                                                        where (code = @code and tenant_id = @tenant_id and member_id = @member_id and is_app = 1 ) or (id = @id and booking_type ='event_booking') ";
                        var cancelExcute = await _dbConnection.ExecuteAsync(updateAppBookingQuery, new { code = cancelReqDto.booking_code, tenant_id = cancelReqDto.tenant_id, member_id = cancelReqDto.member_id, id = cancelReqDto.id }, transaction);
                        if (cancelExcute <= 0)
                        {
                            metaResponse.status_code = 1;
                            metaResponse.message = "Không tìm thấy lịch đặt với mã code: " + cancelReqDto.booking_code;
                            return JsonSerializer.Serialize(new
                            {
                                meta = metaResponse,
                                data = new List<object>()
                            });
                        }
                        else
                        {
                            metaResponse.message = "Hủy lịch đặt thành công";
                            return JsonSerializer.Serialize(new
                            {
                                meta = metaResponse,
                                data = new List<object>()
                            });
                        }

                    }
                    if (rawBookingSchedule.order_id != null)
                    {
                        var totalHour = await _dbConnection.QueryFirstOrDefaultAsync<double>(@"select COALESCE(sum(bp.max_hour), 0) as total_hour from booking_pitches bp
                                                              where bp.code =@code and bp.parent_id  is not null group by bp.code", new { code = cancelReqDto.booking_code }, transaction);
                        await _dbConnection.ExecuteAsync(@"UPDATE orders 
                                                            SET number_rehearsal_used = number_rehearsal_used - @total_hour, updated_at = NOW() 
                                                          WHERE id = @order_id ;", new { order_id = rawBookingSchedule.order_id, total_hour = totalHour }, transaction);
                        _logger.LogInformation($"Cập nhật số buổi tập trong đơn hàng sau khi hủy lịch đặt: Order ID = {rawBookingSchedule.order_id}, Số giờ đã sử dụng = {totalHour}");
                    }
                    if (rawBookingSchedule.deposit_amount > 0 || rawBookingSchedule.member_payment > 0)
                    {

                        try
                        {
                            string cancelBookingScheduleQuery = @"UPDATE booking_pitches
                                                    SET is_cancel = 1,  updated_at = NOW()
                                                    WHERE code = @code ;";

                            await _dbConnection.ExecuteAsync(cancelBookingScheduleQuery, new { code = cancelReqDto.booking_code }, transaction);
                            if (cancelReqDto.total_money <= 0 || cancelReqDto.total_money == null)
                            {
                                cancelReqDto.total_money = rawBookingSchedule.deposit_amount + rawBookingSchedule.member_payment;
                            }
                            if (cancelReqDto.branch_id == null || cancelReqDto.branch_id == 0)
                            {
                                cancelReqDto.branch_id = rawBookingSchedule.branch_id;
                            }
                            if (cancelReqDto.employee_id == null || cancelReqDto.employee_id == 0)
                            {
                                cancelReqDto.employee_id = rawBookingSchedule.employee_id;
                            }
                            if (cancelReqDto.tenant_id == null || cancelReqDto.tenant_id == 0)
                            {
                                cancelReqDto.tenant_id = rawBookingSchedule.tenant_id;
                            }
                            if (cancelReqDto.member_id == null || cancelReqDto.member_id == 0)
                            {
                                cancelReqDto.member_id = rawBookingSchedule.member_id;
                            }
                            if (cancelReqDto.user_id == null || cancelReqDto.user_id == 0)
                            {
                                cancelReqDto.user_id = rawBookingSchedule.user_id;
                            }
                            if (string.IsNullOrEmpty(cancelReqDto.payment_code) || cancelReqDto.payment_code == "string")
                            {
                                cancelReqDto.payment_code = CodeGenerator.GenerateCode();
                            }
                            if (string.IsNullOrEmpty(cancelReqDto.payment_reason) || cancelReqDto.payment_reason == "string")
                            {
                                cancelReqDto.payment_reason = null;
                            }
                            // xuất phiếu chi 
                            string insertDepositSql = @"INSERT INTO gym_incomes 
                                                    (code, order_date, refer_id, refer_type, payment_type,
                                                     total_money, payment_method, member_id, employee_id,
                                                     tenant_id, created_id, updated_id, branch_id, created_at, updated_at, payment_reason)
                                                    VALUES
                                                    (@code, @order_date, @refer_id, @refer_type, @payment_type,
                                                     @total_money, @payment_method, @member_id, @employee_id,
                                                     @tenant_id, @created_id,@updated_id, @branch_id, NOW(), NOW(), @payment_reason );";
                            await _dbConnection.ExecuteAsync(insertDepositSql, new
                            {
                                code = cancelReqDto.payment_code,
                                order_date = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
                                refer_id = rawBookingSchedule.id,
                                refer_type = "booking_pitch",
                                payment_type = cancelReqDto.payment_type ?? "cash",
                                total_money = 0 - cancelReqDto.total_money,
                                payment_method = cancelReqDto.payment_method ?? "other",
                                member_id = cancelReqDto.member_id,
                                tenant_id = cancelReqDto.tenant_id,
                                created_id = cancelReqDto.user_id,
                                updated_id = cancelReqDto.user_id,
                                employee_id = cancelReqDto.employee_id,
                                payment_reason = cancelReqDto.payment_reason,
                                branch_id = cancelReqDto.branch_id
                            }, transaction);

                            transaction.Commit();
                            _dbConnection.Close();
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
                    else
                    {
                        string deleteBookingScheduleQuery = @"Delete from booking_pitches WHERE code = @code;";
                        var cancelExcute = await _dbConnection.ExecuteAsync(deleteBookingScheduleQuery, new { code = cancelReqDto.booking_code }, transaction);
                        if (cancelExcute <= 0)
                        {
                            metaResponse.status_code = 1;
                            metaResponse.message = "Không tìm thấy lịch đặt với mã code: " + cancelReqDto.booking_code;
                            // Rollback giao dịch nếu có lỗi
                            transaction.Rollback();
                            _dbConnection.Close();
                            return JsonSerializer.Serialize(new
                            {
                                meta = metaResponse
                            });
                        }
                    }
                    transaction.Commit();
                    _dbConnection.Close();
                    return JsonSerializer.Serialize(new
                    {
                        meta = metaResponse
                    });
                }
                catch (Exception ex)
                {
                    // Gán giá trị cho metaResponse
                    metaResponse.status_code = 1;
                    metaResponse.message = ex.Message;
                    // Rollback giao dịch nếu có lỗi
                    transaction.Rollback();
                    _dbConnection.Close();
                    var errorResult = new
                    {
                        meta = metaResponse
                    };

                    return JsonSerializer.Serialize(errorResult);
                }
            }

            throw new NotImplementedException();
        }
        public async Task<string> PaymentBookingScheduleASync(PaymentBookingScheduleReqDto paymentBookingScheduleReqDto, CancellationToken cancellation)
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
                        metaResponse.message = string.IsNullOrEmpty(header.TenantId) == true ? "tenant_Id is required." : "" +
                                               string.IsNullOrEmpty(header.UserId) == true ? " user_Id is required." : "";
                        return JsonSerializer.Serialize(new
                        {
                            meta = metaResponse,
                            data = new List<object>()
                        });
                    }
                }
                else
                {
                    paymentBookingScheduleReqDto.tenant_id = string.IsNullOrEmpty(header.TenantId) != true ? uint.Parse(header.TenantId) : null;
                    paymentBookingScheduleReqDto.user_id = string.IsNullOrEmpty(header.UserId) != true ? uint.Parse(header.UserId) : null;
                }
                string bookingScheduleQuery = @"select bp.id, bp.code, bp.member_id, bp.member_payment, bp.total_amount,bp.deposit_amount, bp.final_total_amount from booking_pitches bp 
                                                where  bp.code =@code and bp.parent_id is null ";
                var parameters = new DynamicParameters();
                parameters.Add("@code", paymentBookingScheduleReqDto.code);
                var rawBookingSchedule = await _dbConnection.QueryFirstOrDefaultAsync<VisualDayScheduleDetailDto>(bookingScheduleQuery, parameters);
                if (rawBookingSchedule != null)
                {
                    // Bắt đầu giao dịch
                    if (_dbConnection.State != ConnectionState.Open)
                    {
                        _dbConnection.Open();
                    }
                    using (var transaction = _dbConnection.BeginTransaction())
                    {
                        try
                        {
                            decimal? pointToMoney = 0;
                            var payments = paymentBookingScheduleReqDto.payment_methods.ToList();
                            // Nếu có ít nhất 1 payment là Point, lấy f_convert & point_tenant_id một lần
                            double? fConvertValue = 1;
                            uint? pointTenantId = null;
                            if (payments.Any(p => p.id == 30492u))
                            {
                                string fConvertQuery = @"SELECT ptf.f_convert, ptf.id
                                                        FROM point_functions pf
                                                        JOIN point_tenant_functions ptf ON pf.id = ptf.point_function_id
                                                        WHERE ptf.tenant_id = @tenant_id AND pf.code = 'mark_to_money'";

                                var fConvert = await _dbConnection.QueryFirstOrDefaultAsync<dynamic>(
                                    fConvertQuery,
                                    new { tenant_id = paymentBookingScheduleReqDto.tenant_id },
                                    transaction
                                );

                                if (fConvert != null)
                                {
                                    // giả sử f_convert là double, id là uint/int
                                    fConvertValue = (double)fConvert.f_convert;
                                    pointTenantId = (uint)fConvert.id;
                                }
                            }


                            foreach (var payment in payments)
                            {

                                string insertGymIncometSql = @"INSERT INTO gym_incomes 
                                                (code, order_date, refer_id, refer_type, payment_type,
                                                 total_money, payment_method, member_id, employee_id, bank_account_id,
                                                 tenant_id, created_id, updated_id, branch_id, created_at, updated_at, payment_reason, payment_type_id,
                                                 payment_method_id, payment_type_debit )
                                                VALUES
                                                (@code, @order_date, @refer_id, @refer_type, @payment_type,
                                                 @total_money, @payment_method, @member_id, @employee_id, @bank_account_id,
                                                 @tenant_id, @created_id,@updated_id, @branch_id, NOW(), NOW(),@payment_reason, @payment_type_id,
                                                 @payment_method_id, @payment_type_debit);
                                                 SELECT LAST_INSERT_ID();";
                                var idPaymentPoint = await _dbConnection.ExecuteScalarAsync<uint>(insertGymIncometSql, new
                                {
                                    code = CodeGenerator.GenerateCode(),
                                    order_date = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
                                    refer_id = rawBookingSchedule.id,
                                    refer_type = "booking_pitch",
                                    payment_type = PaymentHelper.GetPaymentMethodName((uint)payment.id),
                                    total_money = payment.id == 30492u ? (decimal)((double)fConvertValue * (double)payment.value) : (decimal)payment.value,
                                    payment_method = paymentBookingScheduleReqDto.payment_method ?? "debit",
                                    member_id = paymentBookingScheduleReqDto.member_id == null ? rawBookingSchedule.member_id : paymentBookingScheduleReqDto.member_id,
                                    tenant_id = paymentBookingScheduleReqDto.tenant_id == null ? rawBookingSchedule.tenant_id : paymentBookingScheduleReqDto.tenant_id,
                                    created_id = paymentBookingScheduleReqDto.user_id == null ? rawBookingSchedule.user_id : paymentBookingScheduleReqDto.user_id,
                                    updated_id = paymentBookingScheduleReqDto.user_id == null ? rawBookingSchedule.user_id : paymentBookingScheduleReqDto.user_id,
                                    employee_id = paymentBookingScheduleReqDto.employee_id == null ? rawBookingSchedule.employee_id : paymentBookingScheduleReqDto.employee_id,
                                    branch_id = paymentBookingScheduleReqDto.branch_id == null ? rawBookingSchedule.branch_id : paymentBookingScheduleReqDto.branch_id,
                                    payment_reason = payment.description,
                                    bank_account_id = payment.bank_acount_id,
                                    payment_type_id = (int)payment.id,
                                    payment_method_id = 1357,
                                    payment_type_debit = payment.id == 31586u ? 1 : 0
                                }, transaction);

                                if (payment.id == 30492u) // nếu là thẻ tín dụng thì lưu vào bảng transaction_payments
                                {

                                    pointToMoney = pointToMoney + (decimal)((double)fConvertValue * (double)payment.value);
                                    string insertPointMemberQuery = @"INSERT INTO point_member 
                                                ( member_id, type, total_point, f_convert,total_money,
                                                 point_tenant_id, order_date, description, tenant_id, created_by,
                                                 created_at, updated_at, payment_id)
                                                VALUES
                                                ( @member_id, @type, @total_point, @f_convert,@total_money,
                                                 @point_tenant_id, @order_date, @description, @tenant_id, @created_by,
                                                 now(), now(), @payment_id);";
                                    await _dbConnection.ExecuteAsync(insertPointMemberQuery, new
                                    {
                                        member_id = paymentBookingScheduleReqDto.member_id == null ? rawBookingSchedule.member_id : paymentBookingScheduleReqDto.member_id,
                                        type = "uot",
                                        total_point = payment.value,
                                        f_convert = (double)fConvertValue,
                                        point_tenant_id = (uint)pointTenantId,
                                        order_date = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
                                        description = "Thanh toán bằng điểm",
                                        tenant_id = paymentBookingScheduleReqDto.tenant_id == null ? rawBookingSchedule.tenant_id : paymentBookingScheduleReqDto.tenant_id,
                                        created_by = paymentBookingScheduleReqDto.user_id == null ? rawBookingSchedule.user_id : paymentBookingScheduleReqDto.user_id,
                                        payment_id = idPaymentPoint,
                                        total_money = (decimal)((double)fConvertValue * (double)payment.value)

                                    }, transaction);
                                }
                            }


                            // tính tổng tiền thanh toán
                            var totalPayment = paymentBookingScheduleReqDto.payment_methods.Where(x => x.id != 30492u).Sum(x => x.value) + pointToMoney;



                            // Cập nhật thông tin thanh toán vào bảng booking_pitches
                            string updateBookingScheduleSql = @"UPDATE booking_pitches
                                                 SET member_payment = @member_payment + member_payment
                                                 WHERE code = @code AND parent_id IS NULL;";
                            await _dbConnection.ExecuteAsync(updateBookingScheduleSql, new
                            {
                                member_payment = totalPayment,
                                code = paymentBookingScheduleReqDto.code
                            }, transaction);

                            // Commit giao dịch nếu mọi thứ thành công
                            transaction.Commit();
                            _dbConnection.Close();
                            if (rawBookingSchedule.member_payment + totalPayment + rawBookingSchedule.deposit_amount >= rawBookingSchedule.final_total_amount)
                            {
                                metaResponse.message = "Thanh toán thành công, hóa đơn đã thanh toán đủ";
                            }
                            else
                            {
                                metaResponse.message = "Thanh toán thành công, số tiền còn lại: " + (rawBookingSchedule.final_total_amount - (rawBookingSchedule.member_payment + rawBookingSchedule.deposit_amount + totalPayment));
                            }
                            rawBookingSchedule.member_payment = (rawBookingSchedule.member_payment + rawBookingSchedule.deposit_amount + totalPayment);
                            var result = new
                            {
                                meta = metaResponse,
                                data = rawBookingSchedule
                            };
                            return JsonSerializer.Serialize(result);
                        }
                        catch (Exception ex)
                        {
                            // Rollback giao dịch nếu có lỗi
                            transaction.Rollback();
                            _dbConnection.Close();
                            metaResponse.status_code = 1;
                            metaResponse.message = "Lỗi khi thực hiện giao dịch: " + ex.Message + "|" + ex.StackTrace;
                            return JsonSerializer.Serialize(new
                            {
                                meta = metaResponse,
                                data = new List<object>()
                            });
                        }
                    }
                }

                if (rawBookingSchedule.member_payment >= rawBookingSchedule.final_total_amount)
                {
                    metaResponse.message = "Hóa đơn đã thanh toán đủ";

                }
                return JsonSerializer.Serialize(new
                {
                    meta = metaResponse,
                    data = rawBookingSchedule
                });
            }
            catch (Exception ex)
            {
                // Gán giá trị cho metaResponse
                metaResponse.status_code = 1;
                metaResponse.message = ex.Message;
                _dbConnection.Close();
                var errorResult = new
                {
                    meta = metaResponse,
                    data = new List<object>()
                };

                return JsonSerializer.Serialize(errorResult);
            }
        }

        public async Task<string> VerifyPaymentAdminAsync(VerifyPaymentAdminReqDto verifyPaymentAdminReqDto, CancellationToken cancellation)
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
                        metaResponse.message = string.IsNullOrEmpty(header.TenantId) == true ? "tenant_Id is required." : "" +
                                               string.IsNullOrEmpty(header.UserId) == true ? " user_Id is required." : "";
                        return JsonSerializer.Serialize(new
                        {
                            meta = metaResponse,
                            data = new List<object>()
                        });
                    }
                }
                else
                {
                    verifyPaymentAdminReqDto.tenant_id = string.IsNullOrEmpty(header.TenantId) != true ? uint.Parse(header.TenantId) : null;
                    verifyPaymentAdminReqDto.user_id = string.IsNullOrEmpty(header.UserId) != true ? uint.Parse(header.UserId) : null;
                }

                // xử lý dữ liệu
                string bookingScheduleQuery = @" select bp.id, bp.code , bp.member_payment, bp.final_total_amount, bp.transfer_proof_image , bp.branch_id, bp.employee_id ,bp.parent_id
                                                from booking_pitches bp where bp.id = @id  and bp.tenant_id = @tenant_id and code=@code and bp.is_app = 1 ";
                var bookingScheduleRaw = await _dbConnection.QueryFirstOrDefaultAsync(bookingScheduleQuery, new { id = verifyPaymentAdminReqDto.booking_id, code = verifyPaymentAdminReqDto.code, tenant_id = verifyPaymentAdminReqDto.tenant_id });
                if (bookingScheduleRaw == null)
                {
                    metaResponse.status_code = 1;
                    metaResponse.message = "Không tìm thấy lịch đặt với mã: " + verifyPaymentAdminReqDto.code;
                    return JsonSerializer.Serialize(new
                    {
                        meta = metaResponse,
                        data = new List<object>()
                    });
                }
                // đặt lại trạng thái thanh toán
                string PaymentStatusApp;
                if ((decimal)bookingScheduleRaw.member_payment + verifyPaymentAdminReqDto.member_payment < bookingScheduleRaw.final_total_amount &&
                    (decimal)bookingScheduleRaw.member_payment + verifyPaymentAdminReqDto.member_payment > 0) PaymentStatusApp = "partial";
                else if ((decimal)bookingScheduleRaw.member_payment + verifyPaymentAdminReqDto.member_payment == 0) PaymentStatusApp = "unpaid";
                else if ((decimal)bookingScheduleRaw.member_payment + verifyPaymentAdminReqDto.member_payment == 0 && !string.IsNullOrEmpty(bookingScheduleRaw.transfer_proof_image)) PaymentStatusApp = "pending";
                else PaymentStatusApp = "paid";

                // Bắt đầu giao dịch
                if (_dbConnection.State != ConnectionState.Open)
                {
                    _dbConnection.Open();
                }
                using (var transaction = _dbConnection.BeginTransaction())
                {
                    try
                    {
                        string updateBookingSql = @"UPDATE booking_pitches
                                            SET 
                                                member_payment = CASE 
                                                                    WHEN booking_type = 'event_booking' THEN member_payment + @member_payment
                                                                    WHEN booking_type <> 'event_booking' AND parent_id IS NULL THEN member_payment + @member_payment
                                                                    ELSE member_payment
                                                                    END,
                                                payment_status_app = @payment_status_app
                                            WHERE  is_app = 1 AND member_id = @member_id
                                                AND
                                                (booking_type = 'event_booking' AND id = @id )
                                                OR (booking_type <> 'event_booking' AND code = @code);
";

                        var affectedRows = await _dbConnection.ExecuteAsync(updateBookingSql, new
                        {
                            id = verifyPaymentAdminReqDto.booking_id,
                            code = verifyPaymentAdminReqDto.code,
                            member_id = verifyPaymentAdminReqDto.member_id,
                            member_payment = verifyPaymentAdminReqDto.member_payment,
                            payment_status_app = PaymentStatusApp
                        }, transaction);
                        // Nếu là event_booking thì update parent_id
                        if (bookingScheduleRaw.parent_id != null)
                        {
                            string updateParentSql = @"UPDATE booking_pitches 
                               SET updated_at = NOW()
                               WHERE id = @parent_id";

                            await _dbConnection.ExecuteAsync(updateParentSql, new { parent_id = bookingScheduleRaw.parent_id }, transaction);
                        }
                        // 2. Insert gym_incomes (phiếu thu)
                        string insertIncomeSql = @" INSERT INTO gym_incomes
                                                    (code, order_date, refer_id, refer_type, payment_reason, payment_type, total_money, 
                                                     employee_id, member_id, created_id, updated_id, branch_id, tenant_id, 
                                                     created_at, updated_at, payment_method, payment_method_id, payment_type_id)
                                                VALUES
                                                    (@code, @order_date, @refer_id, @refer_type, @payment_reason, @payment_type, @total_money, 
                                                     @employee_id, @member_id, @created_id, @updated_id, @branch_id, @tenant_id, 
                                                     @created_at, @updated_at, @payment_method, @payment_method_id, @payment_type_id); ";
                        await _dbConnection.ExecuteAsync(insertIncomeSql, new
                        {
                            code = CodeGenerator.GenerateCode(code: "PT"), // hoặc generator khác
                            order_date = DateTime.Now,
                            refer_id = verifyPaymentAdminReqDto.booking_id,
                            refer_type = "booking_pitch",
                            payment_reason = "Thanh toán lịch đặt sân",
                            payment_type = "bank_transfer",
                            total_money = verifyPaymentAdminReqDto.member_payment,
                            employee_id = bookingScheduleRaw.employee_id,  // cần truyền từ request
                            member_id = verifyPaymentAdminReqDto.member_id,
                            created_id = verifyPaymentAdminReqDto.user_id,   // người tạo phiếu
                            updated_id = verifyPaymentAdminReqDto.user_id,
                            branch_id = bookingScheduleRaw.branch_id,
                            tenant_id = verifyPaymentAdminReqDto.tenant_id,
                            created_at = DateTime.Now,
                            updated_at = DateTime.Now,
                            payment_method = "other",
                            payment_method_id = 1357,
                            payment_type_id = 1356
                        }, transaction);

                        // Commit giao dịch nếu mọi thứ thành công
                        transaction.Commit();
                        _dbConnection.Close();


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
                // update rank hội viên
                var membershipRepo = new MembershipRankRepositories(_dbConnection, _httpContextAccessor);
                await membershipRepo.LevelUpMembershipAsync((uint)verifyPaymentAdminReqDto.member_id, CancellationToken.None);

                // gửi thông báo 

                // AFTER successful commit and before returning (re-open connection if needed for notification)
                try
                {
                    if (_dbConnection.State != System.Data.ConnectionState.Open)
                        _dbConnection.Open();

                    // Simple heuristic: send booking_created notification to main member if available
                    if (verifyPaymentAdminReqDto.member_id.HasValue)
                    {
                        // Build a lightweight message
                        var notificationService = new FirebaseNotificationService(_dbConnection,
                            new ConfigurationBuilder()
                                .AddJsonFile("appsettings.json", optional: true)
                                .AddEnvironmentVariables()
                                .Build());

                        await notificationService.SendBookingConfirmedAsync(
                            bookingId: verifyPaymentAdminReqDto.booking_id,
                            memberId: verifyPaymentAdminReqDto.member_id.Value,
                            causerUserId: verifyPaymentAdminReqDto.user_id ?? 0,
                            title: "Đơn của bạn đã được duyêt",
                            body: $"Mã lịch: {verifyPaymentAdminReqDto.code}",
                            ct: CancellationToken.None);
                    }
                }
                catch { /* swallow notification errors */ }
                var result = new
                {
                    meta = metaResponse,
                    data = verifyPaymentAdminReqDto
                };
                return JsonSerializer.Serialize(result);

            }
            catch (Exception ex)
            {
                // Gán giá trị cho metaResponse
                metaResponse.status_code = 1;
                metaResponse.message = ex.Message;
                _dbConnection.Close();
                var errorResult = new
                {
                    meta = metaResponse,
                    data = new List<object>()
                };

                return JsonSerializer.Serialize(errorResult);
            }
            throw new NotImplementedException();
        }


        #endregion
    }
}
