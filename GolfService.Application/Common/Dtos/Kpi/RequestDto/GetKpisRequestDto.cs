using System.Text.Json.Serialization;

namespace GolfService.Application.Common.Dtos.Kpi.RequestDto;

public class GetKpisRequestDto
{
    [JsonPropertyName("employee_type")]
    public string? EmployeeType { get; set; }

    [JsonPropertyName("start_date")]
    public DateTime? StartDate { get; set; }

    [JsonPropertyName("end_date")]
    public DateTime? EndDate { get; set; }

    [JsonPropertyName("search")]
    public string? Search { get; set; }

    [JsonPropertyName("page")]
    public int Page { get; set; } = 1;

    [JsonPropertyName("page_size")]
    public int PageSize { get; set; } = 20;
}

public enum EmployeeTypeFilter
{
    PT,
    Sale, 
    All
}