using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using GolfService.Application.Common.Dtos.Booking_pitch.RequestDto;
using GolfService.Application.Common.Interfaces.Booking_pitch;
using MediatR;

namespace GolfService.Application.Booking_pitchs.DayBookingSchedule.Command;
public class MoveBookingScheduleCommand : IRequest<string>
{
    public MoveScheduleReqDto moveScheduleReqDto { get; set; }
    public CancellationToken cancellationToken { get; set; }
}
public class MoveBookingScheduleCommandHandler  : IRequestHandler <MoveBookingScheduleCommand, string>
{
    private readonly IDayBookingScheduleRepositories _dayBookingScheduleRepositories;
    public MoveBookingScheduleCommandHandler (IDayBookingScheduleRepositories dayBookingScheduleRepositories)
    {
        _dayBookingScheduleRepositories = dayBookingScheduleRepositories;
    }
    public async Task<string> Handle (MoveBookingScheduleCommand command, CancellationToken cancellationToken)
    {
        return await _dayBookingScheduleRepositories.MoveBookingScheduleAsync(command.moveScheduleReqDto, cancellationToken);
    }
}
