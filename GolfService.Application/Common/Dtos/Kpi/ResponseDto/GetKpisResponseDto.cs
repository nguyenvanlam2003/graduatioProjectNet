using System.Text.Json.Serialization;
using GolfService.Share.Enums;

namespace GolfService.Application.Common.Dtos.Kpi.ResponseDto;

public class GetKpisResponseDto
{
    [JsonPropertyName("total")]
    public int Total { get; set; }

    [JsonPropertyName("page")]
    public int Page { get; set; }

    [JsonPropertyName("page_size")]
    public int PageSize { get; set; }

    [JsonPropertyName("items")]
    public List<KpiItemDto> Items { get; set; } = new List<KpiItemDto>();
}

public class KpiItemDto
{
    [JsonPropertyName("id")]
    public int Id { get; set; }

    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("description")]
    public string? Description { get; set; }

    [JsonPropertyName("start_date")]
    public DateTime StartDate { get; set; }

    [JsonPropertyName("end_date")]
    public DateTime EndDate { get; set; }

    [JsonPropertyName("status")]
    public KpiStatus Status { get; set; }

    [JsonPropertyName("new_members_total")]
    public int NewMembersTotal { get; set; }

    [JsonPropertyName("contracts_total")]
    public int ContractsTotal { get; set; }

    [JsonPropertyName("revenue")]
    public long Revenue { get; set; }

    [JsonPropertyName("teaching_sessions_per_month")]
    public int TeachingSessionsPerMonth { get; set; }

    [JsonPropertyName("branch_id")]
    public int? BranchId { get; set; }

    [JsonPropertyName("employee_ids")]
    public List<int> EmployeeIds { get; set; } = new List<int>();

    [JsonPropertyName("total_employees")]
    public int TotalEmployees { get; set; }

    [JsonPropertyName("employees")]
    public List<KpiEmployeeDto> Employees { get; set; } = new List<KpiEmployeeDto>();
}

public class KpiEmployeeDto
{
    [JsonPropertyName("id")]
    public int Id { get; set; }

    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("is_pt")]
    public bool IsPt { get; set; }
    
    [JsonPropertyName("is_sale")]
    public bool IsSale { get; set; }
}