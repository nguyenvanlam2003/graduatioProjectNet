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
    public class UpdateBookingScheduleMonthChildCommand : IRequest<string>
    {
        public BookingScheduleDto BookingScheduleDto { get; set; }
        public CancellationToken CancellationToken { get; set; }
    }
    public class UpdateBookingScheduleMonthChildCommandHandler : IRequestHandler<UpdateBookingScheduleMonthChildCommand, string>
    {
        private readonly IDayBookingScheduleRepositories _dayBookingScheduleRepositories;
        public UpdateBookingScheduleMonthChildCommandHandler(IDayBookingScheduleRepositories dayBookingScheduleRepositories)
        {
            _dayBookingScheduleRepositories = dayBookingScheduleRepositories;
        }
        public async Task<string> Handle(UpdateBookingScheduleMonthChildCommand request, CancellationToken cancellationToken)
        {
            return await _dayBookingScheduleRepositories.UpdateBookingScheduleMonthChildAsync(request.BookingScheduleDto, cancellationToken);
        }
    }
}
