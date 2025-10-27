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
    public class PaymentBookingScheduleCommand : IRequest<string>
    {
        public PaymentBookingScheduleReqDto paymentBookingScheduleReqDto { get; set; }
        public CancellationToken cancellationToken { get; set; }

    }
    public class PaymentBookingScheduleCommandHandler : IRequestHandler<PaymentBookingScheduleCommand, string>
    {
        private readonly IDayBookingScheduleRepositories _dayBookingScheduleRepositories;
        public PaymentBookingScheduleCommandHandler(IDayBookingScheduleRepositories dayBookingScheduleRepositories)
        {
            _dayBookingScheduleRepositories = dayBookingScheduleRepositories;
        }
        public async Task<string> Handle(PaymentBookingScheduleCommand request, CancellationToken cancellationToken)
        {
            return await _dayBookingScheduleRepositories.PaymentBookingScheduleASync(request.paymentBookingScheduleReqDto, cancellationToken);
        }
    }
}
