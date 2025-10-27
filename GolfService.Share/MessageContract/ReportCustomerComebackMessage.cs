
using GolfService.Share.MessageContract.Commons;

namespace GolfService.Share.MessageContract;
public class ReportCustomerComebackMessage
{
    public string topic { get; set; }
    public string tenant_code { get; set; }
    public int year { get; set; }
    public int by_month_or_precious { get; set; }
    public ConfigMessage? config { get; set; }
    public GlobalMarkerSampleMessage? global_marker { get; set; }
    public List<ReportCustomerComebackMessageDtos>? data { get; set; }
}
public class ReportCustomerComebackMessageDtos
{
    public string? month_year { get; set; }
    public int? number_ticket_odd { get; set; }
    public int? number_customer { get; set; }
    public int? new_customers { get; set; }
    public int? comeback_customer { get; set; }
    public decimal? proportion_comeback { get; set; }
}
