using System.Text.RegularExpressions;
using GolfService.Application.Common.Dtos.ReleaseOfLiability;
using GolfService.Application.Common.Interfaces.ReleaseOfLiability;
using GolfService.Application.Helper.Common;
using MediatR;

namespace GolfService.Application.ReleaseOfLiability.Commands
{
    public class CreateMemberCommandHandler : IRequestHandler<CreateMemberCommand, CreateMemberResponseDto>
    {
        private readonly IMemberRepository _memberRepository;
        private readonly TenantProvider _tenantProvider;

        public CreateMemberCommandHandler(IMemberRepository memberRepository, TenantProvider tenantProvider)
        {
            _memberRepository = memberRepository;
            _tenantProvider = tenantProvider;
        }

        public async Task<CreateMemberResponseDto> Handle(CreateMemberCommand request, CancellationToken cancellationToken)
        {
            // Get tenant_id from TenantProvider
            var tenantId = await _tenantProvider.GetTenantIdAsync(cancellationToken);

            // Validate required fields
            if (string.IsNullOrWhiteSpace(request.FullName))
                throw new ArgumentException("Full name is required");

            if (string.IsNullOrWhiteSpace(request.Email))
                throw new ArgumentException("Email is required");

            if (string.IsNullOrWhiteSpace(request.PhoneNumber))
                throw new ArgumentException("Phone number is required");

            if (string.IsNullOrWhiteSpace(request.EmergencyContact))
                throw new ArgumentException("Emergency contact is required");

            if (!request.AgreedTerms)
                throw new ArgumentException("Must agree to terms and conditions");

            // Check age
            var today = DateOnly.FromDateTime(DateTime.Now);
            var age = today.Year - request.Birthday.Year;
            if (request.Birthday > today.AddYears(-age)) age--;

            // Validate is_adult matches actual age
            if (request.IsAdult && age < 18)
                throw new ArgumentException("is_adult is true but age is under 18. Please check your birthday or is_adult field");

            if (!request.IsAdult && age >= 18)
                throw new ArgumentException("is_adult is false but age is 18 or older. Please check your birthday or is_adult field");

            // Validate parent/guardian name if under 18 (based on actual age)
            if (age < 18)
            {
                if (string.IsNullOrWhiteSpace(request.ParentGuardianName))
                    throw new ArgumentException("Parent/Guardian name is required for users under 18");
            }

            // Parse emergency contact (Name - Phone Number)
            string emergencyContactName = "";
            string emergencyContactPhone = "";

            if (!string.IsNullOrWhiteSpace(request.EmergencyContact))
            {
                // Regex to parse "Name - Phone" format
                var match = Regex.Match(request.EmergencyContact, @"^(.+?)\s*-\s*(.+)$");
                if (match.Success)
                {
                    emergencyContactName = match.Groups[1].Value.Trim();
                    emergencyContactPhone = match.Groups[2].Value.Trim();
                }
                else
                {
                    // If no dash found, try to split by common patterns
                    var parts = request.EmergencyContact.Split(new[] { '-', '–', '—', '|' }, 2);
                    if (parts.Length == 2)
                    {
                        emergencyContactName = parts[0].Trim();
                        emergencyContactPhone = parts[1].Trim();
                    }
                    else
                    {
                        // If still can't parse, use the whole string as name
                        emergencyContactName = request.EmergencyContact.Trim();
                    }
                }
            }

            // Insert new member via repository
            var createMemberDto = new CreateMemberDto
            {
                FullName = request.FullName,
                Birthday = request.Birthday.ToString("yyyy-MM-dd"),
                Email = request.Email,
                PhoneNumber = request.PhoneNumber,
                ContactName = !string.IsNullOrWhiteSpace(emergencyContactName) ? emergencyContactName : request.ParentGuardianName,
                ContactTel = emergencyContactPhone,
                TenantId = tenantId
            };

            var memberId = await _memberRepository.CreateMemberAsync(createMemberDto, cancellationToken);

            return new CreateMemberResponseDto
            {
                Status = "success",
                Message = "Member created successfully"
            };
        }
    }
}
