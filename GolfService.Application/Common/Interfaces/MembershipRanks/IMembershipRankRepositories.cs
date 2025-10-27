using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using GolfService.Application.Common.Dtos;
using GolfService.Application.Common.Dtos.MembershipRanks.RequestDto;

namespace GolfService.Application.Common.Interfaces.MembershipRanks
{
    public interface IMembershipRankRepositories
    {
        Task<string> AddMembershipRankAsync(List<MemberShipRankReqDto> memberShipRankReqDtos , CancellationToken cancellationToken);
        Task<string> ListMembershipRankAsync( CancellationToken cancellationToken);
        Task<string> GetMembershipRankByIdAsync(uint id, CancellationToken cancellationToken);
        Task<string> UpdateMembershipRankAsync(MemberShipRankReqDto memberShipRankReqDto, CancellationToken cancellationToken);
        Task<string> DeleteMembershipRankAsync(uint id, CancellationToken cancellationToken);
        Task<string> LevelUpMembershipAsync(uint id, CancellationToken cancellationToken);
    }
}
