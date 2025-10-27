using System.Threading;
using System.Threading.Tasks;
using GolfService.Application.Common.Dtos.MemberGolfProfiles;

namespace GolfService.Application.Common.Interfaces.MemberGolfProfiles
{
    public interface IMemberGolfProfileRepository
    {
        Task<int> CreateAsync(MemberGolfProfileCreateDto dto, CancellationToken ct);
        Task<MemberGolfProfileResponseDto?> GetAsync(int id, CancellationToken ct);
        Task<IEnumerable<MemberGolfProfileResponseDto>> GetAllAsync(CancellationToken ct);
        Task UpdateAsync(MemberGolfProfileUpdateDto dto, CancellationToken ct);
        Task DeleteAsync(int id, CancellationToken ct);
    }
}
