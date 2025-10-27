namespace GolfService.Application.Common.Dtos.Reports.ReportRevenueHLV;

/* session view report revenue hlv*/
public class ReportRevenueHlvResponse
{
    public string? month_and_quarter { get; set; }
    public int? id_hlv { get; set; }
    public string? name_hlv { get; set; }
    public decimal? total_revenue { get; set; }
}

/* session view reverse report revenue hlv*/
public class ReportRevenueHlvReverseResponse
{
    public string? month_and_quarter { get; set; }
    public int? id_hlv { get; set; }
    public string? name_hlv { get; set; }
    public string? package_service_name { get; set; }
    public decimal? number_package_sell { get; set; }
    public decimal? package_price { get; set; }
    public decimal? revenue_foreach_package { get; set; } /* doanh thu từng gói */
    public decimal? revenue_actual { get; set; } /* doanh thu thực tế*/
}
