using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using GolfService.Application.Common.Dtos.Booking_pitch.RequestDto;
using MediatR;

namespace GolfService.Application.Booking_pitchs.BookingScheuleApp.Command
{
    public class RequestVerifyPaymentAppCommand : IRequest<string>
    {
        public VerifyPaymentAppReqDto VerifyPaymentAppReqDto { get; set; }
        public CancellationToken CancellationToken { get; set; }    

    }
    public class RequestVerifyPaymentAppCommandHandler : IRequestHandler<RequestVerifyPaymentAppCommand, string>
    {
        private readonly Common.Interfaces.Booking_pitch.IBookingScheduleAppRepositories _bookingScheduleAppRepositories;
        public RequestVerifyPaymentAppCommandHandler(Common.Interfaces.Booking_pitch.IBookingScheduleAppRepositories bookingScheduleAppRepositories)
        {
            _bookingScheduleAppRepositories = bookingScheduleAppRepositories;
        }
        public async Task<string> Handle(RequestVerifyPaymentAppCommand request, CancellationToken cancellationToken)
        {
            return await _bookingScheduleAppRepositories.RequestVerifyPaymentAppAsync(request.VerifyPaymentAppReqDto, request.CancellationToken);
        }
    }
}
