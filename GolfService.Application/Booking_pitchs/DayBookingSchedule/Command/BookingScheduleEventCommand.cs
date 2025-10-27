using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using GolfService.Application.Common.Dtos.Booking_pitch.RequestDto;
using GolfService.Application.Common.Interfaces.Booking_pitch;
using MediatR;

namespace GolfService.Application.Booking_pitchs.DayBookingSchedule.Command
{
    public class BookingScheduleEventCommand : IRequest<string>
    {
        public BookingScheduleDto bookingScheduleEventDto { get; set; }
        public CancellationToken cancellationToken { get; set; }
    }
    public class BookingScheduleEventCommandHandler : IRequestHandler<BookingScheduleEventCommand, string>
    {
        private readonly IDayBookingScheduleRepositories _dayBookingScheduleRepositories;
        public BookingScheduleEventCommandHandler(IDayBookingScheduleRepositories dayBookingScheduleRepositories)
        {
            _dayBookingScheduleRepositories = dayBookingScheduleRepositories;
        }
        public async Task<string> Handle(BookingScheduleEventCommand request, CancellationToken cancellationToken)
        {
            return await _dayBookingScheduleRepositories.BookingScheduleEventAsync(request.bookingScheduleEventDto, request.cancellationToken);
        }
    }
}
