using GolfService.Application.Common.Dtos.Booking_pitch.RequestDto;
using GolfService.Application.Common.Interfaces.Booking_pitch;
using MediatR;

namespace GolfService.Application.Booking_pitchs.BookingScheuleApp.Queries
{
    public class ListAppBookingScheduleAppQuery : IRequest<string>
    {
        public BookingScheduleFilterDto BaseRequestDto { get; set; }
        public CancellationToken CancellationToken { get; set; }
    }

    public class ListAppBookingScheduleAppQueryHandler : IRequestHandler<ListAppBookingScheduleAppQuery, string>
    {
        private readonly IBookingScheduleAppRepositories _bookingScheduleAppRepositories;

        public ListAppBookingScheduleAppQueryHandler(IBookingScheduleAppRepositories bookingScheduleAppRepositories)
        {
            _bookingScheduleAppRepositories = bookingScheduleAppRepositories;
        }

        public async Task<string> Handle(ListAppBookingScheduleAppQuery request, CancellationToken cancellationToken)
        {
            return await _bookingScheduleAppRepositories.ListAppBookingScheduleAppAsync(request.BaseRequestDto, cancellationToken);
        }
    }
}
