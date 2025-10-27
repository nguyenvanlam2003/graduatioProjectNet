using System.Text.Json.Serialization;
using Swashbuckle.AspNetCore.Annotations;

namespace GolfService.Application.Common.Dtos.Kpi.RequestDto;

public class KpiReportExportExcelRequestDto
{
    [SwaggerParameter("Tiêu đề báo cáo")]
    [JsonPropertyName("topic")]
    public string Topic { get; set; } = string.Empty;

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
}