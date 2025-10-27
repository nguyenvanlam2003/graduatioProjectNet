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
    public class VerifyPaymentAdminCommand : IRequest<string>
    {
        public VerifyPaymentAdminReqDto VerifyPaymentAdminReqDto { get; set; }
        public CancellationToken CancellationToken { get; set; }
    }
    public class VerifyPaymentAdminCommandHandler : IRequestHandler<VerifyPaymentAdminCommand, string>
    {
        private readonly IDayBookingScheduleRepositories _dayBookingScheduleRepositories;
        public VerifyPaymentAdminCommandHandler(IDayBookingScheduleRepositories dayBookingScheduleRepositories)
        {
            _dayBookingScheduleRepositories = dayBookingScheduleRepositories;
        }
        public async Task<string> Handle(VerifyPaymentAdminCommand command,CancellationToken cancellation)
        {
            return await _dayBookingScheduleRepositories.VerifyPaymentAdminAsync(command.VerifyPaymentAdminReqDto, command.CancellationToken);
        }

    }
}

