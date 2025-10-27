using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using GolfService.Application.Common.Interfaces.Booking_pitch;
using GolfService.Share.Enums;
using MediatR;

namespace GolfService.Application.Booking_pitchs.DayBookingSchedule.Command;
public class ChangeBookingScheduleMonthChildCommand : IRequest<string>
{
    public int id { get; set; }
    public string code { get; set; }
    public BookingScheduleChildAction action { get; set; }
}

public class ChangeBookingScheduleMonthChildCommandHandler : IRequestHandler<ChangeBookingScheduleMonthChildCommand , string>
{
    private readonly IDayBookingScheduleRepositories _dayBookingScheduleRepositories;
    public ChangeBookingScheduleMonthChildCommandHandler (IDayBookingScheduleRepositories dayBookingScheduleRepositories)
    {
        _dayBookingScheduleRepositories = dayBookingScheduleRepositories;
    }
    public  async Task<string> Handle (ChangeBookingScheduleMonthChildCommand command, CancellationToken cancellation)
    {
        return await _dayBookingScheduleRepositories.ChangeBookingScheduleMonthChildAsync(command.id , command.code ,command.action, cancellation);
    }
} 
