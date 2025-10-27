using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using GolfService.Application.Common.Dtos.MemberGolfProfiles;

namespace GolfService.Application.Common.Interfaces.MemberGolfProfiles
{
    public interface IMemberGolfMeasurementRepository
    {
        Task<int> CreateAsync(MemberGolfMeasurementCreateDto dto, CancellationToken ct);
        Task<MemberGolfMeasurementResponseDto?> GetAsync(int id, CancellationToken ct);
        Task<IEnumerable<MemberGolfMeasurementResponseDto>> GetAllAsync(int? memberId, CancellationToken ct);
        Task UpdateAsync(MemberGolfMeasurementUpdateDto dto, CancellationToken ct);
        Task DeleteAsync(int id, CancellationToken ct);
        Task<(byte[] Data, string ContentType)?> GetTrackmanImageAsync(int id, CancellationToken ct);
        Task<bool> SetTrackmanImageAsync(int id, byte[] data, string contentType, long size, CancellationToken ct);
        Task<bool> RemoveTrackmanImageAsync(int id, CancellationToken ct);
    }
}
