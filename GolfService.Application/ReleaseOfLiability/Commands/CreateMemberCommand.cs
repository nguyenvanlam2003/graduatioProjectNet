using GolfService.Application.Common.Dtos.ReleaseOfLiability;
using MediatR;

namespace GolfService.Application.ReleaseOfLiability.Commands
{
    public class CreateMemberCommand : IRequest<CreateMemberResponseDto>
    {
        public bool IsAdult { get; set; }
        public string? ParentGuardianName { get; set; }
        public string FullName { get; set; } = string.Empty;
        public DateOnly Birthday { get; set; }
        public string Email { get; set; } = string.Empty;
        public string PhoneNumber { get; set; } = string.Empty;
        public string EmergencyContact { get; set; } = string.Empty;
        public bool AgreedTerms { get; set; }
    }
}
