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
    public class BookingScheduleFixedMonthCommand : IRequest<string>
    {
        public BookingScheduleDto bookingScheduleFixedMonthDto { get; set; }
        public CancellationToken cancellationToken { get; set; }
    }
    public class BookingScheduleFixedMonthCommandHandler : IRequestHandler<BookingScheduleFixedMonthCommand, string>
    {
        private readonly IDayBookingScheduleRepositories _dayBookingScheduleRepositories;
        public BookingScheduleFixedMonthCommandHandler(IDayBookingScheduleRepositories dayBookingScheduleRepositories)
        {
            _dayBookingScheduleRepositories = dayBookingScheduleRepositories;
        }
        public async Task<string> Handle(BookingScheduleFixedMonthCommand request, CancellationToken cancellationToken)
        {
            return await _dayBookingScheduleRepositories.BookingScheduleFixedMonthAsync(request.bookingScheduleFixedMonthDto, request.cancellationToken);
        }
    }
}
