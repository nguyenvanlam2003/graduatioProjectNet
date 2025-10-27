using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using GolfService.Application.Common.Dtos.Booking_pitch.RequestDto;
using GolfService.Application.Common.Interfaces.Booking_pitch;
using MediatR;

namespace GolfService.Application.Booking_pitchs.BookingScheuleApp.Queries
{
    public class ListDayBookingScheduleAppQuery : IRequest<string>
    {
        public BookingScheduleFilterDto BaseRequestDto { get; set; }
        public CancellationToken CancellationToken { get; set; }
    }
    public class ListDayBookingScheduleAppQueryHandler : IRequestHandler<ListDayBookingScheduleAppQuery, string>
    {
        private readonly IBookingScheduleAppRepositories _bookingScheduleAppRepositories;
        public ListDayBookingScheduleAppQueryHandler(IBookingScheduleAppRepositories bookingScheduleAppRepositories)
        {
            _bookingScheduleAppRepositories = bookingScheduleAppRepositories;
        }
        public async Task<string> Handle(ListDayBookingScheduleAppQuery request, CancellationToken cancellationToken)
        {
            return await _bookingScheduleAppRepositories.ListDayBookingScheduleAppAsync(request.BaseRequestDto, cancellationToken);
        }
    }
}
