
using GolfService.Share.MessageContract.Commons;

namespace GolfService.Share.MessageContract;
public class ReportRetailBehaviorMessage
{
    public string topic { get; set; }
    public string tenant_code { get; set; }
    public int year { get; set; }
    public int by_month_or_precious { get; set; }
    public ConfigMessage? config { get; set; }
    public GlobalMarkerSampleMessage? global_marker { get; set; }
    public List<ReportRetailBehaviorMessageDtos>? data { get; set; }
}

public class ReportRetailBehaviorMessageDtos
{
    public string? month_and_year { get; set; }
    public int? total_ticket_odd { get; set; }
    public int? total_unique_member { get; set; }
    public decimal? Average_frequency { get; set; }
    public string? favorite_service { get; set; }
    public int? total_unique_member_checkin { get; set; }
    public int? repeat_count_member_checkin { get; set; }
    public decimal? ratio_customer_back { get; set; }

}
