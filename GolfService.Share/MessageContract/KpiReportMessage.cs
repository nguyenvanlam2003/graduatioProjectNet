using GolfService.Share.SeeWork;
using GolfService.Share.MessageContract.Commons;

namespace GolfService.Share.MessageContract;

public class KpiReportMessage
{
    public string topic { get; set; } = string.Empty;
    public string tenant_code { get; set; } = string.Empty;
    public List<int>? branch_ids { get; set; }
    public DateTime? start_date { get; set; }
    public DateTime? end_date { get; set; }
    public List<int>? employee_ids { get; set; }
    public ConfigMessage? config { get; set; }
    public GlobalMarkerSampleMessage? global_marker { get; set; }
    public List<KpiReportItemMessageDto>? data { get; set; }
}

public class KpiReportItemMessageDto
{
    public int EmployeeId { get; set; }
    public int STT { get; set; }
    public string EmployeeCode { get; set; } = string.Empty;
    public string EmployeeName { get; set; } = string.Empty;
    public string KpiName { get; set; } = string.Empty;
    public KpiMetricMessageDto NewMembers { get; set; } = new();
    public KpiMetricMessageDto Contracts { get; set; } = new();
    public KpiMetricMessageDto Revenue { get; set; } = new();
    public KpiMetricMessageDto TeachingSessions { get; set; } = new();
}

public class KpiMetricMessageDto
{
    public decimal Target { get; set; }
    public decimal Actual { get; set; }
    public decimal Percentage { get; set; }
}