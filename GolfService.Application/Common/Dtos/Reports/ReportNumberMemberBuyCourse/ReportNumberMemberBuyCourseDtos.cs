namespace GolfService.Application.Common.Dtos.Reports.ReportNumberMemberBuyCourse;
public class ReportNumberMemberBuyCourseDtos
{
    public string? month_year { get; set; }
    public int? total_customer { get; set; }
    public int? member_buy_course { get; set; }
    public int? student_citadel_member { get; set; }
    public decimal? ratio_member_buy_course { get; set; }
    public decimal? ratio_student_citadel_member { get; set; }
}

public class BothReportNumberMemberBuyCourseReverseDtos
{
    public string? month_year { get; set; }
    public int? member_id { get; set; }
    public string? member_name { get; set; }
}
