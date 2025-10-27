using System.Text.Json.Serialization;

namespace GolfService.Application.Common.Dtos.Kpi.ResponseDto;

public class KpiNewMemberDetailItemDto
{
    [JsonPropertyName("stt")]
    public int STT { get; set; }

    [JsonPropertyName("member_code")]
    public string MemberCode { get; set; } = string.Empty;

    [JsonPropertyName("member_name")]
    public string MemberName { get; set; } = string.Empty;

    [JsonPropertyName("created_date")]
    public DateTime CreatedDate { get; set; }
}