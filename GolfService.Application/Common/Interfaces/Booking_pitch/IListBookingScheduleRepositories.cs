using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using GolfService.Application.Common.Dtos;
using GolfService.Application.Common.Dtos.Booking_pitch.RequestDto;

namespace GolfService.Application.Common.Interfaces.Booking_pitch
{
    public interface IListBookingScheduleRepositories
    {
        Task<string> ListDayBookingScheduleAsync(BookingScheduleFilterDto baseRequestDto,CancellationToken cancellation);
        Task<string> DetailDayBookingScheduleAsync(string code, CancellationToken cancellation);
    }
}
