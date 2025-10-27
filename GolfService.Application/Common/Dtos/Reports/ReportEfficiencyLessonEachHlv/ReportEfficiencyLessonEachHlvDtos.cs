namespace GolfService.Application.Common.Dtos.Reports.ReportEfficiencyLessonEachHlv;
public class ReportEfficiencyLessonEachHlvDtos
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
