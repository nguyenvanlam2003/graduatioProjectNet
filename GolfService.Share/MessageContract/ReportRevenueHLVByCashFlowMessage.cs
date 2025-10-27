using GolfService.Share.MessageContract.Commons;

namespace GolfService.Share.MessageContract;

/* report revenue by HLV */
public class ReportRevenueHLVByCashFlowMessage
{
    public string topic { get; set; }
    public string tenant_code { get; set; }
    public int year { get; set; }
    public int by_month_or_precious { get; set; }
    public int[]? employeeIds { get; set; }
    public ConfigMessage? config { get; set; }
    public GlobalMarkerSampleMessage? global_marker { get; set; }
    public List<ReportRevenueHlvResponseMessage>? data { get; set; }
}

public class ReportRevenueHlvResponseMessage
{
    public string? month_and_quarter { get; set; }
    public int? id_hlv { get; set; }
    public string? name_hlv { get; set; }
    public decimal? total_revenue { get; set; }
}


/* report revenue hlv by cash flow reverse message */
public class ReportRevenueHLVByCashFlowReverseMessage
{
    public string topic { get; set; }
    public string tenant_code { get; set; }
    public string by_month_or_precious { get; set; }
    public int id_hlv { get; set; }
    public ConfigMessage? config { get; set; }
    public GlobalMarkerSampleMessage? global_marker { get; set; }
    public List<ReportRevenueHlvReverseResponseMessage>? data { get; set; }
}
public class ReportRevenueHlvReverseResponseMessage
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
