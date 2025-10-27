using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using GolfService.Application.Common.Interfaces.MembershipRanks;
using MediatR;

namespace GolfService.Application.Booking_pitchs.MembershipRank.Command
{
    public class DeleteMemberRankCommand : IRequest<string>
    {
        public uint Id { get; set; }
        public CancellationToken CancellationToken { get; set; }
    }
    public class DeleteMemberRankCommandHandler : IRequestHandler<DeleteMemberRankCommand, string>
    {
        private readonly IMembershipRankRepositories _membershipRankRepositories;
        public DeleteMemberRankCommandHandler(IMembershipRankRepositories membershipRankRepositories)
        {
            _membershipRankRepositories = membershipRankRepositories;
        }
        public async Task<string> Handle(DeleteMemberRankCommand request, CancellationToken cancellationToken)
        {
            return await _membershipRankRepositories.DeleteMembershipRankAsync(request.Id, request.CancellationToken);
        }
    }
}
