using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using GolfService.Application.Common.Interfaces.Booking_pitch;
using MediatR;

namespace GolfService.Application.Booking_pitchs.BookingScheuleApp.Queries
{
    public class DetailDayBookingScheduleAppQuery : IRequest<string>
    {
        public string Code { get; set; }
        public uint? MemberId { get; set; }
        public CancellationToken CancellationToken { get; set; }
    }
    public class DetailDayBookingScheduleAppQueryHandler : IRequestHandler<DetailDayBookingScheduleAppQuery, string>
    {
        private readonly IBookingScheduleAppRepositories _bookingScheduleAppRepositories;
        public DetailDayBookingScheduleAppQueryHandler(IBookingScheduleAppRepositories bookingScheduleAppRepositories)
        {
            _bookingScheduleAppRepositories = bookingScheduleAppRepositories;
        }
        public async Task<string> Handle(DetailDayBookingScheduleAppQuery request, CancellationToken cancellationToken)
        {
            return await _bookingScheduleAppRepositories.DetailDayBookingScheduleAppAsync( request.Code, request.MemberId, cancellationToken);
        }
    }
}
