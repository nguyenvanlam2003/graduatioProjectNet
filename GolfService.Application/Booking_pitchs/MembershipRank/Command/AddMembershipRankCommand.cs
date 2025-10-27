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
    public class AddMembershipRankCommand  : IRequest<string>
    {
        public List<MemberShipRankReqDto> MemberShipRankReqDtos { get; set; }
        public CancellationToken CancellationToken { get; set; }
    }
    public class AddmembershipRankCommandHandler : IRequestHandler<AddMembershipRankCommand, string>
    {
        private readonly IMembershipRankRepositories _membershipRankRepositories;
        public AddmembershipRankCommandHandler(IMembershipRankRepositories membershipRankRepositories)
        {
            _membershipRankRepositories = membershipRankRepositories;
        }
        public async Task<string> Handle(AddMembershipRankCommand request, CancellationToken cancellationToken)
        {
            return await _membershipRankRepositories.AddMembershipRankAsync(request.MemberShipRankReqDtos, request.CancellationToken);
        }
    }
}
