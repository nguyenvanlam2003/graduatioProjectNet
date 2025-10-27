
using GolfService.Share.MessageContract.Commons;

namespace GolfService.Share.MessageContract;
/* view liss*/
public class ReportRevenueFromHlvBySbddMessage
{
    public string topic { get; set; }
    public string tenant_code { get; set; }
    public int year { get; set; }
    public int by_month_or_precious { get; set; }
    public int[]? employeeIds { get; set; }
    public ConfigMessage? config { get; set; }
    public GlobalMarkerSampleMessage? global_marker { get; set; }
    public List<ReportRevenueFromHvlBySbddDtoMessage>? data { get; set; }
}

public class ReportRevenueFromHvlBySbddDtoMessage
{
    public string? month_year { get; set; }
    public int? id_hlv { get; set; }
    public string? name_hlv { get; set; }
    public decimal? total_revenue { get; set; }
}

/* view reverse list*/

public class ReportRevenueFromHlvBySbddReverseMessage
{
    public string topic { get; set; }
    public string tenant_code { get; set; }
    public string by_month_or_precious { get; set; }
    public int? id_hlv { get; set; }
    public ConfigMessage? config { get; set; }
    public GlobalMarkerSampleMessage? global_marker { get; set; }
    public List<ReportRevenueFromHlvBySdddReverseDtoMessage>? data { get; set; }
}
public class ReportRevenueFromHlvBySdddReverseDtoMessage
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
