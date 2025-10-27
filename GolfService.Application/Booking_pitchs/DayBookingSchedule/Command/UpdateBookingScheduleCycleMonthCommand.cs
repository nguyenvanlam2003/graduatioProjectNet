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
    public class UpdateBookingScheduleCycleMonthCommand :IRequest<string>
    {
        public BookingScheduleDto updateBookingScheduleCycleMonthDto { get; set; }
        public CancellationToken cancellationToken { get; set; }
    }
    public class UpdateBookingScheduleCycleMonthCommandHandler : IRequestHandler<UpdateBookingScheduleCycleMonthCommand, string>
    {
        private readonly IDayBookingScheduleRepositories _dayBookingScheduleRepositories;
        public UpdateBookingScheduleCycleMonthCommandHandler(IDayBookingScheduleRepositories dayBookingScheduleRepositories)
        {
            _dayBookingScheduleRepositories = dayBookingScheduleRepositories;
        }
        public async Task<string> Handle(UpdateBookingScheduleCycleMonthCommand request, CancellationToken cancellationToken)
        {
            return await _dayBookingScheduleRepositories.UpdateBookingScheduleCycleMonthAsync(request.updateBookingScheduleCycleMonthDto, cancellationToken);
        }
    }
}
