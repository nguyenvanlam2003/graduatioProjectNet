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
    public class UpdateBookingScheduleEventCommand : IRequest<string>
    {
        public BookingScheduleDto updateBookingScheduleEventDto { get; set; }
        public CancellationToken cancellationToken { get; set; }
    }
    public class UpdateBookingScheduleEventCommandHandler : IRequestHandler<UpdateBookingScheduleEventCommand, string>
    {
        private readonly IDayBookingScheduleRepositories _dayBookingScheduleRepositories;
        public UpdateBookingScheduleEventCommandHandler(IDayBookingScheduleRepositories dayBookingScheduleRepositories)
        {
            _dayBookingScheduleRepositories = dayBookingScheduleRepositories;
        }
        public async Task<string> Handle(UpdateBookingScheduleEventCommand request, CancellationToken cancellationToken)
        {
            return await _dayBookingScheduleRepositories.UpdateBookingScheduleEventAsync(request.updateBookingScheduleEventDto, request.cancellationToken);
        }
    }

}
