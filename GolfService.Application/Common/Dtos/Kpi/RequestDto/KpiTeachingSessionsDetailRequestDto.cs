using System.Text.Json.Serialization;
using Swashbuckle.AspNetCore.Annotations;

namespace GolfService.Application.Common.Dtos.Kpi.RequestDto;

public class KpiTeachingSessionsDetailRequestDto
{
    [SwaggerParameter("Tiêu đề báo cáo")]
    [JsonPropertyName("topic")]
    public string Topic { get; set; } = string.Empty;

    [SwaggerParameter("Danh sách ID chi nhánh")]
    [JsonPropertyName("branch_ids")]
    public List<int>? BranchIds { get; set; } = new List<int>();

    [SwaggerParameter("Thời gian bắt đầu")]
    [JsonPropertyName("start_date")]
    public DateTime StartDate { get; set; }

    [SwaggerParameter("Thời gian kết thúc")]
    [JsonPropertyName("end_date")]
    public DateTime EndDate { get; set; }

    [SwaggerParameter("ID nhân viên")]
    [JsonPropertyName("employee_id")]
    public int EmployeeId { get; set; }
}