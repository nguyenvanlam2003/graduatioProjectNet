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
    public class UpdateVisualDayBookingScheduleCommand : IRequest<string>
    {
        public BookingScheduleDto updateVisualDayBookingScheduleDto { get; set; } // Ngày bắt đầu
        public CancellationToken cancellationToken { get; set; } // Ngày kết thúc
    }
    public class UpdateVisualDayBookingScheduleCommandHandler : IRequestHandler<UpdateVisualDayBookingScheduleCommand, string>
    {
        private readonly IDayBookingScheduleRepositories _dayBookingScheduleRepositories;
        public UpdateVisualDayBookingScheduleCommandHandler(IDayBookingScheduleRepositories dayBookingScheduleRepositories)
        {
            _dayBookingScheduleRepositories = dayBookingScheduleRepositories;
        }
        public async Task<string> Handle(UpdateVisualDayBookingScheduleCommand request, CancellationToken cancellationToken)
        {
            var result = await _dayBookingScheduleRepositories.UpdateVisualDayBookingScheduleAsync(request.updateVisualDayBookingScheduleDto, cancellationToken);
            return result;
        }
    }
}
