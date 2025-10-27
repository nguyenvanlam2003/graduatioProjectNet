using System.Text.Json.Serialization;

namespace GolfService.Application.Common.Dtos.Kpi.ResponseDto;

public class CreateKpiResponseDto
{
    [JsonPropertyName("id")]
    public int Id { get; set; }

    [JsonPropertyName("status")]
    public string Status { get; set; } = string.Empty;

    [JsonPropertyName("message")]
    public string Message { get; set; } = string.Empty;

    [JsonPropertyName("warning")]
    public string? Warning { get; set; }

    [JsonPropertyName("employee_ids")]
    public List<int> EmployeeIds { get; set; } = new List<int>();
}