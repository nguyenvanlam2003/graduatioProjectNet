using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using GolfService.Application.Common.Dtos.Booking_pitch.RequestDto;
using GolfService.Application.Common.Interfaces.Booking_pitch;
using MediatR;

namespace GolfService.Application.Booking_pitchs.BookingScheuleApp.Command
{
    public class AddMemberBookingEventAppCommand : IRequest<string>
    {
        public BookingScheduleDto addMemberBookingEventDto { get; set; }
        public CancellationToken cancellation { get; set; }
    }
    public class AddMemberBookingEventAppCommandHandler : IRequestHandler<AddMemberBookingEventAppCommand, string>
    {
        private readonly IBookingScheduleAppRepositories _bookingScheduleAppRepositories;
        public AddMemberBookingEventAppCommandHandler(IBookingScheduleAppRepositories bookingScheduleAppRepositories)
        {
            _bookingScheduleAppRepositories = bookingScheduleAppRepositories;
        }
        public async Task<string> Handle(AddMemberBookingEventAppCommand request, CancellationToken cancellationToken)
        {
            return await _bookingScheduleAppRepositories.AddMemberBookingScheduleEventAppAsync(request.addMemberBookingEventDto, request.cancellation);
        }
    }
}
