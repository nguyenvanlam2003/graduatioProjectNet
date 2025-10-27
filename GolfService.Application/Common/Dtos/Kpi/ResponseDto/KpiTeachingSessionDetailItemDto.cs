using System.Text.Json.Serialization;

namespace GolfService.Application.Common.Dtos.Kpi.ResponseDto;

public class KpiTeachingSessionDetailItemDto
{
    [JsonPropertyName("stt")]
    public int STT { get; set; }

    [JsonPropertyName("student_name")]
    public string StudentName { get; set; } = string.Empty;

    [JsonPropertyName("session_date")]
    public DateTime SessionDate { get; set; }
}