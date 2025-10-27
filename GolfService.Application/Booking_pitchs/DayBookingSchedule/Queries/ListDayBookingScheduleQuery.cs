using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using GolfService.Application.Common.Dtos;
using GolfService.Application.Common.Dtos.Booking_pitch.RequestDto;
using GolfService.Application.Common.Interfaces.Booking_pitch;
using MediatR;

namespace GolfService.Application.Booking_pitchs.DayBookingSchedule.Queries
{
    public class ListDayBookingScheduleQuery : IRequest<string>
    {
        public BookingScheduleFilterDto BaseRequestDto { get; set; }
        public CancellationToken CancellationToken { get; set; }
    }
    public class ListBookingScheduleQueryHandler : IRequestHandler<ListDayBookingScheduleQuery, string> 
    {
        private readonly IListBookingScheduleRepositories _listBookingScheduleRepositories;
        public ListBookingScheduleQueryHandler(IListBookingScheduleRepositories listBookingScheduleRepositories)
        {
            _listBookingScheduleRepositories = listBookingScheduleRepositories;
        }
        public async Task<string> Handle(ListDayBookingScheduleQuery request, CancellationToken cancellationToken)
        {
            return await _listBookingScheduleRepositories.ListDayBookingScheduleAsync(request.BaseRequestDto, cancellationToken);
        }
    }
}
