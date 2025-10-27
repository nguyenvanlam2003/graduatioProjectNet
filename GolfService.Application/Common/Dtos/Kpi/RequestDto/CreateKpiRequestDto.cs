using System.Text.Json.Serialization;
using GolfService.Share.Enums;

namespace GolfService.Application.Common.Dtos.Kpi.RequestDto;

public class CreateKpiRequestDto
{
    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("employee_ids")]
    public List<int> EmployeeIds { get; set; } = new List<int>();

    [JsonPropertyName("new_members_total")]
    public int NewMembersTotal { get; set; } = 0;

    [JsonPropertyName("contracts_total")]
    public int ContractsTotal { get; set; } = 0;

    [JsonPropertyName("revenue")]
    public long Revenue { get; set; } = 0;

    [JsonPropertyName("teaching_sessions_per_month")]
    public int TeachingSessionsPerMonth { get; set; } = 0;

    [JsonPropertyName("start_date")]
    public DateTime StartDate { get; set; }

    [JsonPropertyName("end_date")]
    public DateTime EndDate { get; set; }

    [JsonPropertyName("status")]    
    public KpiStatus? Status { get; set; } = KpiStatus.Active;

    [JsonPropertyName("description")]
    public string? Description { get; set; }

    [JsonPropertyName("branch_id")]
    public int? BranchId { get; set; }
}