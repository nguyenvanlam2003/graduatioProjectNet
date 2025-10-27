using GolfService.Share.MessageContract.Commons;

namespace GolfService.Share.MessageContract;
public class ReportNumberMemberBuyCourseMessage
{
    public string topic { get; set; }
    public string tenant_code { get; set; }
    public int year { get; set; }
    public ConfigMessage? config { get; set; }
    public GlobalMarkerSampleMessage? global_marker { get; set; }
    public List<ReportNumberMemberBuyCourseMessageDtos>? data { get; set; }
}
public class ReportNumberMemberBuyCourseMessageDtos
{
    public string? month_year { get; set; }
    public int? total_customer { get; set; }
    public int? member_buy_course { get; set; }
    public int? student_citadel_member { get; set; }
    public decimal? ratio_member_buy_course { get; set; }
    public decimal? ratio_student_citadel_member { get; set; }
}
