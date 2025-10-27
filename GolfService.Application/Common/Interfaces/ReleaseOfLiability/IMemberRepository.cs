using GolfService.Application.Common.Dtos.ReleaseOfLiability;

namespace GolfService.Application.Common.Interfaces.ReleaseOfLiability
{
    public interface IMemberRepository
    {
        Task<int> CreateMemberAsync(CreateMemberDto dto, CancellationToken cancellationToken);
    }

    public class CreateMemberDto
    {
        public string FullName { get; set; } = string.Empty;
        public string Birthday { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string PhoneNumber { get; set; } = string.Empty;
        public string? ContactName { get; set; }
        public string? ContactTel { get; set; }
        public int TenantId { get; set; }
    }
}
