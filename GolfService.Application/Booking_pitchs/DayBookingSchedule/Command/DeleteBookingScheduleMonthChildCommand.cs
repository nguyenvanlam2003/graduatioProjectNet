using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using GolfService.Application.Common.Interfaces.Booking_pitch;
using MediatR;

namespace GolfService.Application.Booking_pitchs.DayBookingSchedule.Command
{
    public class DeleteBookingScheduleMonthChildCommand : IRequest<string>
    {
        public int id { get; set; }
        public string code { get; set; }
        public CancellationToken CancellationToken { get; set; }
    }
    public class DeleteBookingScheduleMonthChildCommandHandler : IRequestHandler<DeleteBookingScheduleMonthChildCommand,string> 
    {
        private readonly IDayBookingScheduleRepositories _dayBookingScheduleRepositories;
        public DeleteBookingScheduleMonthChildCommandHandler (IDayBookingScheduleRepositories dayBookingScheduleRepositories)
        {
            _dayBookingScheduleRepositories = dayBookingScheduleRepositories;
        }
        public async Task<string> Handle(DeleteBookingScheduleMonthChildCommand request ,CancellationToken cancellationToken)
        {
            return await _dayBookingScheduleRepositories.DeleteBookingScheduleMonthChildAsync(request.id , request.code , cancellationToken);
        } 

    }
}
