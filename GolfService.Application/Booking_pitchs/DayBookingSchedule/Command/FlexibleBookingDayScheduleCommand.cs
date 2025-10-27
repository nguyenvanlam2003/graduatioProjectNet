using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using GolfService.Application.Common.Dtos.Booking_pitch.RequestDto;
using GolfService.Application.Common.Interfaces.Booking_pitch;
using MediatR;

namespace GolfService.Application.Booking_pitchs.DayBookingSchedule.Command
{
    public class FlexibleBookingDayScheduleCommand : IRequest<string>
    {
        public BookingScheduleDto flexibleDayScheduleDto { get; set; }

        public CancellationToken cancellationToken { get; set; }
    }
    public class FlexiableBookingDayScheduleQueyHandler : IRequestHandler<FlexibleBookingDayScheduleCommand, string>
    {
        private readonly IDayBookingScheduleRepositories _dayBookingScheduleRepositories;
        public FlexiableBookingDayScheduleQueyHandler(IDayBookingScheduleRepositories dayBookingScheduleRepositories)
        {
            _dayBookingScheduleRepositories = dayBookingScheduleRepositories;
        }
        public async Task<string> Handle(FlexibleBookingDayScheduleCommand request, CancellationToken cancellationToken)
        {
            return await _dayBookingScheduleRepositories.FlexibleBookingScheduleAsync(request.flexibleDayScheduleDto, cancellationToken);
        }
    }
}
