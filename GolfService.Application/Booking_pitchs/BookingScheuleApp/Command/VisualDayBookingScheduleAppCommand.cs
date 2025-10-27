using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using GolfService.Application.Common.Dtos.Booking_pitch.RequestDto;
using GolfService.Application.Common.Interfaces.Booking_pitch;
using MediatR;

namespace GolfService.Application.Booking_pitchs.BookingScheuleApp.Command
{
    public class VisualDayBookingScheduleAppCommand : IRequest<string>
    {
        public BookingScheduleDto bookingScheduleDto { get; set; }
        public CancellationToken CancellationToken { get; set; }
    }
    public class VisualDayBookingScheduleAppCommandHandler : IRequestHandler<VisualDayBookingScheduleAppCommand, string>
    {
        private readonly IBookingScheduleAppRepositories _bookingScheduleAppRepositories;
        public VisualDayBookingScheduleAppCommandHandler(IBookingScheduleAppRepositories bookingScheduleAppRepositories)
        {
            _bookingScheduleAppRepositories = bookingScheduleAppRepositories;
        }
        public async Task<string> Handle(VisualDayBookingScheduleAppCommand request, CancellationToken cancellationToken)
        {
            return await _bookingScheduleAppRepositories.VisualDayBookingScheduleAppAsync(request.bookingScheduleDto, cancellationToken);
        }
    }
}
