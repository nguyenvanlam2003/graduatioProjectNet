using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using GolfService.Application.Common.Interfaces.Booking_pitch;
using MediatR;

namespace GolfService.Application.Booking_pitchs.DayBookingSchedule.Queries
{
    public class DetailDayBookingScheduleQuery : IRequest<string>
    {
        public string code { get; set; } // Mã lịch đặt sân
        public CancellationToken cancellationToken { get; set; } // Token hủy yêu cầu
    }
    public class DetailDayBookingScheduleQueryHandler : IRequestHandler<DetailDayBookingScheduleQuery, string>
    {
        private readonly IListBookingScheduleRepositories _listBookingScheduleRepositories;
        public DetailDayBookingScheduleQueryHandler(IListBookingScheduleRepositories listBookingScheduleRepositories)
        {
            _listBookingScheduleRepositories = listBookingScheduleRepositories;
        }
        public async Task<string> Handle(DetailDayBookingScheduleQuery request, CancellationToken cancellationToken)
        {
            var result = await _listBookingScheduleRepositories.DetailDayBookingScheduleAsync(request.code, cancellationToken);
            return result;
        }
    }
}
