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
    public class UpdateBookingScheduleFixedMonthCommand :IRequest<string>
    {
        public BookingScheduleDto updateBookingScheduleFixedMonthDto { get; set; }
        public CancellationToken cancellationToken { get; set; }
    }
    public class UpdateBookingScheduleFixedMonthCommandHandler : IRequestHandler<UpdateBookingScheduleFixedMonthCommand, string>
    {
        private readonly IDayBookingScheduleRepositories _dayBookingScheduleRepositories;
        public UpdateBookingScheduleFixedMonthCommandHandler(IDayBookingScheduleRepositories dayBookingScheduleRepositories)
        {
            _dayBookingScheduleRepositories = dayBookingScheduleRepositories;
        }
        public async Task<string> Handle(UpdateBookingScheduleFixedMonthCommand request, CancellationToken cancellationToken)
        {
            return await _dayBookingScheduleRepositories.UpdateBookingScheduleFixedMonthAsync(request.updateBookingScheduleFixedMonthDto, cancellationToken);
        }
    }
}
