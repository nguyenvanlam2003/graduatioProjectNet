using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using GolfService.Application.Common.Interfaces.Booking_pitch;
using MediatR;

namespace GolfService.Application.Booking_pitchs.BookingScheuleApp.Queries
{
    public class GetMembershipRankAppQuery : IRequest<string>
    {
        public uint? member_id { get; set; } 
    }
    public class GetMembershipRankAppQueryHandler : IRequestHandler<GetMembershipRankAppQuery, string>
    {
        private readonly IBookingScheduleAppRepositories _bookingScheduleAppRepositories;
        public GetMembershipRankAppQueryHandler( IBookingScheduleAppRepositories bookingScheduleAppRepositories)
        {
            _bookingScheduleAppRepositories = bookingScheduleAppRepositories;
        }
        public async Task<string> Handle(GetMembershipRankAppQuery request, CancellationToken cancellationToken)
        {
            return await _bookingScheduleAppRepositories.GetMembershipRankAppAsync(request.member_id, cancellationToken);
        }

    }
}


