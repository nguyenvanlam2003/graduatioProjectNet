using GolfService.Share.MessageContract.Commons;

namespace GolfService.Share.MessageContract;
public class ReportSegmentMemberByValueMessage
{
    public string topic { get; set; }
    public string tenant_code { get; set; }
    public List<int>? member_ids { get; set; }
    public string? member_name { get; set; } // Tên thành viên (có thể dùng để lọc)
    public decimal? level_spending { get; set; } // Mức chi tiêu tối thiểu
    public DateTime start_date { get; set; }
    public DateTime end_date { get; set; }
    public ConfigMessage? config { get; set; }
    public GlobalMarkerSampleMessage? global_marker { get; set; }
    public List<ReportSegmentMemberByValueMessageDtos>? data { get; set; }
}
public class ReportSegmentMemberByValueMessageDtos
{
    public int? member_id { get; set; }
    public string? member_name { get; set; }
    public string? type_memberr { get; set; }
    public decimal? revenue_member { get; set; }
    public decimal? revenue_lesson { get; set; }
    public decimal? revenue_service { get; set; }
    public decimal? revenue_purchasing_sale { get; set; }
    public decimal? total_spending { get; set; }
}
