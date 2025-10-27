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
    public class BookingScheduleCycleMonthCommand : IRequest<string>
    {
        public BookingScheduleDto bookingScheduleCycleMonth { get; set; }
        public CancellationToken cancellationToken { get; set; }
    }
    public class BookingScheduleCycleMonthHandler : IRequestHandler<BookingScheduleCycleMonthCommand, string>
    {
        private readonly IDayBookingScheduleRepositories _dayBookingScheduleRepositories;
        public BookingScheduleCycleMonthHandler(IDayBookingScheduleRepositories dayBookingScheduleRepositories)
        {
            _dayBookingScheduleRepositories = dayBookingScheduleRepositories;
        }
        public async Task<string> Handle(BookingScheduleCycleMonthCommand request, CancellationToken cancellationToken)
        {
            return await _dayBookingScheduleRepositories.BookingScheduleCycleMonthAsync(request.bookingScheduleCycleMonth, request.cancellationToken);
        }
    }
}
