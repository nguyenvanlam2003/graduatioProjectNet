using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using GolfService.Application.Common.Interfaces.Booking_pitch;
using MediatR;

namespace GolfService.Application.Booking_pitchs.DayBookingSchedule.Queries
{
    public class ViewBookingScheduleQuery : IRequest<string>
    {
        public string start_date { get; set; } // Ngày bắt đầu
        public string end_date { get; set; } // Ngày kết thúc
        public uint branch_id { get; set; }
       
    }
    public class ViewBookingScheduleQueryHandler : IRequestHandler<ViewBookingScheduleQuery, string>
    {
        private readonly IDayBookingScheduleRepositories _dayBookingScheduleRepositories;
        public ViewBookingScheduleQueryHandler(IDayBookingScheduleRepositories dayBookingScheduleRepositories)
        {
            _dayBookingScheduleRepositories = dayBookingScheduleRepositories;
        }   
        public async Task<string> Handle(ViewBookingScheduleQuery request, CancellationToken cancellationToken)
        {
             var result = await _dayBookingScheduleRepositories.ViewBookingScheduleAsync(request.start_date, request.end_date, request.branch_id,cancellationToken);
             return result;
        }
    }
}
