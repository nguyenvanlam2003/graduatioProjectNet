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
    public class UpdateQuickBookingDayScheduleCommand : IRequest<string>
    {
        public BookingScheduleDto updateQuickBookingDayDto { get; set; }
        public CancellationToken cancellationToken { get; set; }
    }
    public class UpdateQuickBookingDayScheduleCommandHandler : IRequestHandler<UpdateQuickBookingDayScheduleCommand, string>
    {
        private readonly IDayBookingScheduleRepositories _dayBookingScheduleRepositories;
        public UpdateQuickBookingDayScheduleCommandHandler(IDayBookingScheduleRepositories dayBookingScheduleRepositories)
        {
            _dayBookingScheduleRepositories = dayBookingScheduleRepositories;
        }
        public async Task<string> Handle(UpdateQuickBookingDayScheduleCommand request, CancellationToken cancellationToken)
        {
            return await _dayBookingScheduleRepositories.UpdateQuickBookingDayScheduleAsync(request.updateQuickBookingDayDto, cancellationToken);
        }
    }
}
