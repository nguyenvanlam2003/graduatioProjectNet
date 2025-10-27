using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using GolfService.Application.Common.Dtos.Booking_pitch.RequestDto;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace GolfService.Infrastructure.Helper.booking_pitchs
{
    public static class DateTimeHelper
    {
        public static TimeSpan? GetTime(string? dateString)
        {
            if (DateTime.TryParse(dateString, out DateTime dateTime))
            {
                return dateTime.TimeOfDay; // Trả về TimeSpan
            }
            return null;
        }
        public static void ConvertDateToWeekday(VisualDayScheduleDetailDto ? dto)
        {
            DateTime date= DateTime.Parse(dto.start_date ?? DateTime.Now.ToString("yyyy-MM-dd"));
            switch (date.DayOfWeek)
            {
                case DayOfWeek.Monday:
                    dto.is_mon = 1;
                    break;
                case DayOfWeek.Tuesday:
                    dto.is_tus = 1;
                    break;
                case DayOfWeek.Wednesday:
                    dto.is_wed = 1;
                    break;
                case DayOfWeek.Thursday:
                    dto.is_thurs = 1;
                    break;
                case DayOfWeek.Friday:
                    dto.is_fri = 1;
                    break;
                case DayOfWeek.Saturday:
                    dto.is_sat = 1;
                    break;
                case DayOfWeek.Sunday:
                    dto.is_sun = 1;
                    break;
            }
        }
        public static void GetDayOfWeek(BookingScheduleDto dto)
        {
            if (string.IsNullOrEmpty(dto.start_date) || dto.start_date == "string")
            {
                dto.start_date = DateTime.Today.ToString("yyyy-MM-dd");
            }
            // Chuyển đổi start_date thành DateTime
            if (DateTime.TryParse(dto.start_date, out DateTime date))
            {
                // Gán giá trị 1 cho ngày tương ứng
                switch (date.DayOfWeek)
                {
                    case DayOfWeek.Monday:
                        dto.is_mon = 1;
                        break;
                    case DayOfWeek.Tuesday:
                        dto.is_tus = 1;
                        break;
                    case DayOfWeek.Wednesday:
                        dto.is_wed = 1;
                        break;
                    case DayOfWeek.Thursday:
                        dto.is_thurs = 1;
                        break;
                    case DayOfWeek.Friday:
                        dto.is_fri = 1;
                        break;
                    case DayOfWeek.Saturday:
                        dto.is_sat = 1;
                        break;
                    case DayOfWeek.Sunday:
                        dto.is_sun = 1;
                        break;
                }
            }
            if (dto.detail?.Any() == true)
            {
                foreach (var item in dto.detail)
                {
                    if (string.IsNullOrEmpty(item.start_date) || item.start_date == "string")
                    {
                        item.start_date = DateTime.Today.ToString("yyyy-MM-dd HH:mm:ss");
                    }
                    // Chuyển đổi start_date thành DateTime
                    if (DateTime.TryParse(item.start_date, out DateTime dateDetail))
                    {
                        // Gán giá trị 1 cho ngày tương ứng
                        switch (dateDetail.DayOfWeek)
                        {
                            case DayOfWeek.Monday:
                                item.is_mon = 1;
                                break;
                            case DayOfWeek.Tuesday:
                                item.is_tus = 1;
                                break;
                            case DayOfWeek.Wednesday:
                                item.is_wed = 1;
                                break;
                            case DayOfWeek.Thursday:
                                item.is_thurs = 1;
                                break;
                            case DayOfWeek.Friday:
                                item.is_fri = 1;
                                break;
                            case DayOfWeek.Saturday:
                                item.is_sat = 1;
                                break;
                            case DayOfWeek.Sunday:
                                item.is_sun = 1;
                                break;
                        }
                    }
                }
            }
        }

        public static void GetDayOfWeekMonthCycle(BookingScheduleDto dto)
        {
            if (dto.detail?.Any() == true)
            {
                foreach (var item in dto.detail)
                {
                    if (string.IsNullOrEmpty(item.start_date) || item.start_date == "string")
                    {
                        item.start_date = DateTime.Today.ToString("yyyy-MM-dd HH:mm:ss");
                    }
                    // Chuyển đổi start_date thành DateTime
                    if (DateTime.TryParse(item.start_date, out DateTime dateDetail))
                    {
                        // Gán giá trị 1 cho ngày tương ứng
                        switch (dateDetail.DayOfWeek)
                        {
                            case DayOfWeek.Monday:
                                item.is_mon = 1;
                                dto.is_mon = 1;
                                break;
                            case DayOfWeek.Tuesday:
                                item.is_tus = 1;
                                dto.is_tus = 1;
                                break;
                            case DayOfWeek.Wednesday:
                                item.is_wed = 1;
                                dto.is_wed = 1;
                                break;
                            case DayOfWeek.Thursday:
                                item.is_thurs = 1;
                                dto.is_thurs = 1;
                                break;
                            case DayOfWeek.Friday:
                                item.is_fri = 1;
                                dto.is_fri = 1;
                                break;
                            case DayOfWeek.Saturday:
                                item.is_sat = 1;
                                dto.is_sat = 1;
                                break;
                            case DayOfWeek.Sunday:
                                item.is_sun = 1;
                                dto.is_sun = 1;
                                break;
                        }
                    }
                }
            }
        }
    }
}
