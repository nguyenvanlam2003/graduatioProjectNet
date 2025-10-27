using System.Text.Json.Serialization;

namespace GolfService.Application.Common.Dtos.ReleaseOfLiability
{
    public class CreateMemberResponseDto
    {
        [JsonPropertyName("status")]
        public string Status { get; set; } = string.Empty;

        [JsonPropertyName("message")]
        public string Message { get; set; } = string.Empty;
    }
}
