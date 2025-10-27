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
    public class PaymentTicketEnvetCommand : IRequest<string>
    {
        public PaymentTicketEventReqDto Request { get; set; }
        public CancellationToken Cancellation { get; set; }
    }
    public class PaymentTicketEnvetCommandHandler : IRequestHandler<PaymentTicketEnvetCommand, string>
    {
        private readonly IDayBookingScheduleRepositories _dayBookingScheduleRepositories;
        public PaymentTicketEnvetCommandHandler(IDayBookingScheduleRepositories dayBookingScheduleRepositories)
        {
            _dayBookingScheduleRepositories = dayBookingScheduleRepositories;
        }
        public async Task<string> Handle(PaymentTicketEnvetCommand request, CancellationToken cancellationToken)
        {
            return await _dayBookingScheduleRepositories.PaymentTicketEventAsync(request.Request, request.Cancellation);
        }
    }
}
