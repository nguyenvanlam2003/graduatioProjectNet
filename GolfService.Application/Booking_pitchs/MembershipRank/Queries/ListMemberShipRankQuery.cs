using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using GolfService.Application.Common.Dtos;
using GolfService.Application.Common.Interfaces.MembershipRanks;
using MediatR;

namespace GolfService.Application.Booking_pitchs.MembershipRank.Queries
{
    public class ListMemberShipRankQuery : IRequest<string>
    {
        public CancellationToken CancellationToken { get; set; }
    }
    public class ListMemberShipRankQueryHandler : IRequestHandler<ListMemberShipRankQuery, string>
    {
        private readonly IMembershipRankRepositories _membershipRankRepositories;
        public ListMemberShipRankQueryHandler(IMembershipRankRepositories membershipRankRepositories)
        {
            _membershipRankRepositories = membershipRankRepositories;
        }
        public async Task<string> Handle(ListMemberShipRankQuery request, CancellationToken cancellationToken)
        {
            return await _membershipRankRepositories.ListMembershipRankAsync( request.CancellationToken);
        }
    }
}
