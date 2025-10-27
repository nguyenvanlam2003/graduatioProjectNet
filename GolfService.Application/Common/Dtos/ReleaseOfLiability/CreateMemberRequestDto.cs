using System.Text.Json.Serialization;

namespace GolfService.Application.Common.Dtos.ReleaseOfLiability
{
    public class CreateMemberRequestDto
    {
        [JsonPropertyName("is_adult")]
        public bool IsAdult { get; set; }

        [JsonPropertyName("parent_guardian_name")] // contact_name
        public string? ParentGuardianName { get; set; }

        [JsonPropertyName("full_name")]
        public string FullName { get; set; } = string.Empty;

        [JsonPropertyName("birthday")]
        public DateOnly Birthday { get; set; }

        [JsonPropertyName("email")]
        public string Email { get; set; } = string.Empty;

        [JsonPropertyName("phone_number")] // tel
        public string PhoneNumber { get; set; } = string.Empty;

        [JsonPropertyName("emergency_contact")] // contact_tell: ec_name - ec_tel
        public string EmergencyContact { get; set; } = string.Empty;

        [JsonPropertyName("agreed_terms")]
        public bool AgreedTerms { get; set; }
    }
}
