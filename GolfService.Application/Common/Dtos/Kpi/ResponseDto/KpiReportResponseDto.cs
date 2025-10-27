using System.Text.Json.Serialization;

namespace GolfService.Application.Common.Dtos.Kpi.ResponseDto;

public class KpiReportResponseDto
{
    [JsonPropertyName("total")]
    public int Total { get; set; }

    [JsonPropertyName("page")]
    public int Page { get; set; }

    [JsonPropertyName("page_size")]
    public int PageSize { get; set; }

    [JsonPropertyName("items")]
    public List<KpiReportItemDto> Items { get; set; } = new List<KpiReportItemDto>();
}

public class KpiReportItemDto
{
    [JsonPropertyName("stt")]
    public int STT { get; set; }

    [JsonPropertyName("employee_id")]
    public int EmployeeId { get; set; }

    [JsonPropertyName("employee_code")]
    public string EmployeeCode { get; set; } = string.Empty;

    [JsonPropertyName("employee_name")]
    public string EmployeeName { get; set; } = string.Empty;

    [JsonPropertyName("kpi_name")]
    public string KpiName { get; set; } = string.Empty;

    [JsonPropertyName("new_members")]
    public KpiMetricDto NewMembers { get; set; } = new KpiMetricDto();

    [JsonPropertyName("contracts")]
    public KpiMetricDto Contracts { get; set; } = new KpiMetricDto();

    [JsonPropertyName("revenue")]
    public KpiMetricDto Revenue { get; set; } = new KpiMetricDto();

    [JsonPropertyName("teaching_sessions")]
    public KpiMetricDto TeachingSessions { get; set; } = new KpiMetricDto();
}

public class KpiMetricDto
{
    [JsonPropertyName("target")]
    public decimal Target { get; set; }

    [JsonPropertyName("actual")]
    public decimal Actual { get; set; }

    [JsonPropertyName("percentage")]
    public decimal Percentage { get; set; }
}