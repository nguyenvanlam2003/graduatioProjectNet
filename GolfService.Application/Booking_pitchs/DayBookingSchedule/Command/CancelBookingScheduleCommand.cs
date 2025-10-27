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
    public class CancelBookingScheduleCommand : IRequest<string>
    {
        public CancelReqDto CancelReqDto { get; set; }
        public CancellationToken CancellationToken { get; set; }
    }
    public class CancelBookingScheduleCommandHandler : IRequestHandler<CancelBookingScheduleCommand, string>
    {
        private readonly IDayBookingScheduleRepositories _dayBookingScheduleRepositories;
        public CancelBookingScheduleCommandHandler(IDayBookingScheduleRepositories dayBookingScheduleRepositories)
        {
            _dayBookingScheduleRepositories = dayBookingScheduleRepositories;
        }
        public async Task<string> Handle(CancelBookingScheduleCommand request, CancellationToken cancellationToken)
        {
            return await _dayBookingScheduleRepositories.CancelBookingScheduleAsync(request.CancelReqDto, cancellationToken);
        }
    }
}
