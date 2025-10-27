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
    public class AddMemeberBookingEventCommand : IRequest<string>
    {
        public BookingScheduleDto addMemberBookingEventDto { get; set; }
        public CancellationToken cancellation { get; set; }
    }
    public class AddMemeberBookingEventCommandHandler : IRequestHandler<AddMemeberBookingEventCommand, string>
    {
        private readonly IDayBookingScheduleRepositories _dayBookingScheduleRepositories;
        public AddMemeberBookingEventCommandHandler(IDayBookingScheduleRepositories dayBookingScheduleRepositories)
        {
            _dayBookingScheduleRepositories = dayBookingScheduleRepositories;
        }
        public async Task<string> Handle(AddMemeberBookingEventCommand request, CancellationToken cancellationToken)
        {
            return await _dayBookingScheduleRepositories.AddMemberBookingScheduleEventAsync(request.addMemberBookingEventDto, request.cancellation);
        }
    }
}
