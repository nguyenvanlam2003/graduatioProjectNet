namespace GolfService.Application.Common.Dtos.Reports.ReportSegmentMemberByValue;
public class ReportSegmentMemberByValueDtos
{
    public int? member_id { get; set; }
    public string? member_name { get; set; }
    public string? type_member { get; set; }
    public decimal? revenue_member { get; set; }
    public decimal? revenue_lesson { get; set; }
    public decimal? revenue_service { get; set; }
    public decimal? revenue_purchasing_sale { get; set; }
    public decimal? total_spending { get; set; }
}
