using GolfService.Share.MessageContract.Commons;

namespace GolfService.Share.MessageContract;
public class ReportTypeMemberAndSeniorMemberMessage
{
    public string topic { get; set; }
    public string tenant_code { get; set; }
    public int year { get; set; }
    public int by_month_or_precious { get; set; }
    public decimal? from_type_member { get; set; }
    public decimal? to_type_member { get; set; }
    public decimal? from_number_year_continue_is_member { get; set; }
    public decimal? to_number_year_continue_is_member { get; set; }
    public ConfigMessage? config { get; set; }
    public GlobalMarkerSampleMessage? global_marker { get; set; }
    public List<ReportTypeMemberAndSeniorMemberMessageDtos>? data { get; set; }
}
public class ReportTypeMemberAndSeniorMemberMessageDtos
{
    public string? month_year { get; set; }
    public int? id_customer { get; set; }
    public string? name_customer { get; set; }
    public decimal? number_year { get; set; }
    public string? type_package { get; set; }
    public decimal? number_year_continue_is_member { get; set; }
}
