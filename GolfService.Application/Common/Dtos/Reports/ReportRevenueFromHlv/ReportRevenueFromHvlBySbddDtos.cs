namespace GolfService.Application.Common.Dtos.Reports.ReportRevenueFromHlv;
public class ReportRevenueFromHvlBySbddDtos
{
    public string? month_year { get; set; }
    public int? id_hlv { get; set; }
    public string? name_hlv { get; set; }
    public decimal? total_revenue { get; set; }
}

public class ReportRevenueFromHlvBySdddReverseDtos
{
    public string? month_year { get; set; }
    public int? id_hlv { get; set; }
    public string? name_hlv { get; set; }
    public string? name_member { get; set; }
    public string? package_lesson { get; set; }
    public int? number_session_taught { get; set; }
    public decimal? price_package { get; set; }
    public int? total_number_session { get; set; } /* tổng số buổi*/
    public decimal? price_tb_session { get; set; } /* giá trung bình mỗi buổi */
    public decimal? revenue_foreach_lesson { get; set; } /* doanh thu từng lesson */
}



