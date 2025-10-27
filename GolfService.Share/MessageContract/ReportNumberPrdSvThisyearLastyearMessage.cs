using GolfService.Share.MessageContract.Commons;

namespace GolfService.Share.MessageContract;
public class ReportNumberPrdSvThisyearLastyearMessage
{
    public string topic { get; set; }
    public string tenant_code { get; set; }
    public List<int>? type_prd_svc_ids { get; set; }
    public int year { get; set; }
    public ConfigMessage? config { get; set; }
    public GlobalMarkerSampleMessage? global_marker { get; set; }
    public List<ReportNumberProductLastYearThisYearMessageDtos>? data { get; set; }
}
public class ReportNumberProductLastYearThisYearMessageDtos
{
    public int? year { get; set; }
    public int? service_id { get; set; }
    public string? type_services { get; set; }
    public int? number_sell_last_year { get; set; }
    public int? number_sell_this_year { get; set; }
    public decimal? growth { get; set; }
}
