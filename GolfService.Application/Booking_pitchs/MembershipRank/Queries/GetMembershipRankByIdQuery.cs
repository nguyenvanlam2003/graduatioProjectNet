using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using GolfService.Application.Common.Interfaces.MembershipRanks;
using MediatR;

namespace GolfService.Application.Booking_pitchs.MembershipRank.Queries
{
    public class GetMembershipRankByIdQuery : IRequest<string>
    {
        public uint Id { get; set; }
        public CancellationToken CancellationToken { get; set; }
    }
    public class GetMembershipRankByIdQueryHandler : IRequestHandler<GetMembershipRankByIdQuery, string>
    {
        private readonly IMembershipRankRepositories _membershipRankRepositories;
        public GetMembershipRankByIdQueryHandler(IMembershipRankRepositories membershipRankRepositories)
        {
            _membershipRankRepositories = membershipRankRepositories;
        }
        public async Task<string> Handle(GetMembershipRankByIdQuery request, CancellationToken cancellationToken)
        {
            return await _membershipRankRepositories.GetMembershipRankByIdAsync(request.Id, request.CancellationToken);
        }
    }
}
