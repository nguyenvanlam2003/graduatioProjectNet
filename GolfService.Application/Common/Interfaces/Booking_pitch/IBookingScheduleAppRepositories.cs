using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using GolfService.Application.Common.Dtos.Booking_pitch.RequestDto;

namespace GolfService.Application.Common.Interfaces.Booking_pitch
{
    public interface IBookingScheduleAppRepositories
    {
        Task<string> VisualDayBookingScheduleAppAsync(BookingScheduleDto request, CancellationToken cancellation);
        Task<string> AddMemberBookingScheduleEventAppAsync(BookingScheduleDto request, CancellationToken cancellation);
        Task<string> ListDayBookingScheduleAppAsync(BookingScheduleFilterDto baseRequestDto, CancellationToken cancellation);
        Task<string> DetailDayBookingScheduleAppAsync( string code, uint? member_id, CancellationToken cancellation);
        Task<string> ListAppBookingScheduleAppAsync(BookingScheduleFilterDto baseRequestDto, CancellationToken cancellation);
        Task<string> RequestVerifyPaymentAppAsync(VerifyPaymentAppReqDto request, CancellationToken cancellation);
        Task<string> GetMembershipRankAppAsync(uint? member_id , CancellationToken cancellation);
    }
}
