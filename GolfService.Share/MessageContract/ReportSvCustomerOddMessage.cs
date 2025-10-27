
using GolfService.Share.MessageContract.Commons;

namespace GolfService.Share.MessageContract;
public class ReportSvCustomerOddMessage
{
    public string topic { get; set; }
    public string tenant_code { get; set; }
    public int year { get; set; }
    public int by_month_or_precious { get; set; }
    public ConfigMessage? config { get; set; }
    public GlobalMarkerSampleMessage? global_marker { get; set; }
    public List<ReportServiceCustomerOddDtoMessage>? data { get; set; }
}
public class ReportServiceCustomerOddDtoMessage
{
    public string? month_and_year { get; set; }
    public int? number_ticket_odd { get; set; }
    public int? number_ticket_line { get; set; }
    public int? number_ticket_teetime { get; set; }
    public int? number_ticket_combo { get; set; }
    public decimal? total_revenue { get; set; }
    public decimal? growth_number_compared_first { get; set; }
    public decimal? growth_revenue_compared_first { get; set; }
}

public class ReportSvCustomerOddReverseMessage
{
    public string topic { get; set; }
    public string tenant_code { get; set; }
    public string by_month_or_precious { get; set; }
    public ConfigMessage? config { get; set; }
    public GlobalMarkerSampleMessage? global_marker { get; set; }
    public List<ReportServiceCustomerOddReverseDtoMessage>? data { get; set; }
}
public class ReportServiceCustomerOddReverseDtoMessage
{
    public string? day_month_year { get; set; }
    public string? customer_name { get; set; }
    public string? customer_tel { get; set; }
    public string? type_service { get; set; }
    public decimal? total_revenue { get; set; }
}
