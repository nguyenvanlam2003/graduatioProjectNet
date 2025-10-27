using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using GolfService.Application.Common.Dtos.MembershipRanks.RequestDto;
using GolfService.Application.Common.Interfaces.MembershipRanks;
using MediatR;

namespace GolfService.Application.Booking_pitchs.MembershipRank.Command
{
    public class UpdateMemberRankCommand : IRequest<string>
    {
        public MemberShipRankReqDto MemberShipRankReqDto { get; set; }
        public CancellationToken CancellationToken { get; set; }
    }
    public class UpdateMemberRankCommandHandler : IRequestHandler<UpdateMemberRankCommand, string>
    {
        private readonly IMembershipRankRepositories _membershipRankRepositories;
        public UpdateMemberRankCommandHandler(IMembershipRankRepositories membershipRankRepositories)
        {
            _membershipRankRepositories = membershipRankRepositories;
        }
        public async Task<string> Handle(UpdateMemberRankCommand request, CancellationToken cancellationToken)
        {
            return await _membershipRankRepositories.UpdateMembershipRankAsync(request.MemberShipRankReqDto, request.CancellationToken);
        }
    }
}
