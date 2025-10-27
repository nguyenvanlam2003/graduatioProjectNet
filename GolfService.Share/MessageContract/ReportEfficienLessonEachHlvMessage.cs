using GolfService.Share.MessageContract.Commons;

namespace GolfService.Share.MessageContract;
public class ReportEfficienLessonEachHlvMessage
{
    public string topic { get; set; }
    public string tenant_code { get; set; }
    public int year { get; set; }
    public int by_month_or_precious { get; set; }
    public List<int>? employee_ids { get; set; } // List of employee IDs to filter by
    public ConfigMessage? config { get; set; }
    public GlobalMarkerSampleMessage? global_marker { get; set; }
    public List<ReportEfficiencyLessonEachHlvMessageDtos>? data { get; set; }
}
public class ReportEfficiencyLessonEachHlvMessageDtos
{
    public string? month_year { get; set; }
    public int? id_hlv { get; set; }
    public string? name_hlv { get; set; }
    public int? number_teach_member { get; set; }
    public int? number_teach_class { get; set; }
    public int? total_number_teach { get; set; }
    public int? number_member_old { get; set; }
    public int? number_member_new { get; set; }
    public string? proportion_continue_study { get; set; }
}
