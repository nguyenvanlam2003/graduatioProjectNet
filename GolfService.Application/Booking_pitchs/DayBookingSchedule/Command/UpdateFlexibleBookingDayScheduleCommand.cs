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
    public class UpdateFlexibleBookingDayScheduleCommand : IRequest<string>
    {
        public BookingScheduleDto updateFlexibleBookingDayDto { get; set; }
        public CancellationToken cancellationToken { get; set; }
    }
    public class UpdateFlexibleBookingDayScheduleCommandHandler : IRequestHandler<UpdateFlexibleBookingDayScheduleCommand, string>
    {
        private readonly IDayBookingScheduleRepositories _dayBookingScheduleRepositories;
        public UpdateFlexibleBookingDayScheduleCommandHandler(IDayBookingScheduleRepositories dayBookingScheduleRepositories)
        {
            _dayBookingScheduleRepositories = dayBookingScheduleRepositories;
        }
        public async Task<string> Handle(UpdateFlexibleBookingDayScheduleCommand request, CancellationToken cancellationToken)
        {
            return await _dayBookingScheduleRepositories.UpdateFlexibleBookingScheduleAsync(request.updateFlexibleBookingDayDto, cancellationToken);
        }
    }
}
