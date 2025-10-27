using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using GolfService.Application.Common.Interfaces.MembershipRanks;
using MediatR;

namespace GolfService.Application.Booking_pitchs.MembershipRank.Command
{
    public class LevelUpMembershipCommand : IRequest<string>
    {
        public uint MemberId { get; set; }
        public CancellationToken CancellationToken { get; set; }
    }
    public class LevelUpMembershipCommandHandler : IRequestHandler<LevelUpMembershipCommand, string>
    {
        private readonly IMembershipRankRepositories _membershipRankRepositories;
        public LevelUpMembershipCommandHandler(IMembershipRankRepositories membershipRankRepositories)
        {
            _membershipRankRepositories = membershipRankRepositories;
        }
        public async Task<string> Handle(LevelUpMembershipCommand request, CancellationToken cancellationToken)
        {
            return await _membershipRankRepositories.LevelUpMembershipAsync(request.MemberId, request.CancellationToken);
        }
    }
}
