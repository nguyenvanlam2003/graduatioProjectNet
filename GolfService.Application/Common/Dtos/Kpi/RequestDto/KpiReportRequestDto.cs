using System.Text.Json.Serialization;
using Swashbuckle.AspNetCore.Annotations;

namespace GolfService.Application.Common.Dtos.Kpi.RequestDto;

public class KpiReportRequestDto
{
    [SwaggerParameter("Danh sách ID chi nhánh")]
    [JsonPropertyName("branch_ids")]
    public List<int>? BranchIds { get; set; } = new List<int>();

    [SwaggerParameter("Thời gian bắt đầu hiệu lực KPI")]
    [JsonPropertyName("start_date")]
    public DateTime? StartDate { get; set; }

    [SwaggerParameter("Thời gian kết thúc hiệu lực KPI")]
    [JsonPropertyName("end_date")]
    public DateTime? EndDate { get; set; }

    [SwaggerParameter("Danh sách ID nhân viên (có thể chọn nhiều hoặc tất cả)")]
    [JsonPropertyName("employee_ids")]
    public List<int>? EmployeeIds { get; set; } = new List<int>();

    [SwaggerParameter("Tìm kiếm theo tên nhân viên")]
    [JsonPropertyName("employee_name_search")]
    public string? EmployeeNameSearch { get; set; }
}