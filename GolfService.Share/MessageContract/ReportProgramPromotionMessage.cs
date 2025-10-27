using GolfService.Share.MessageContract.Commons;

namespace GolfService.Share.MessageContract;
public class ReportProgramPromotionMessage
{
    public string topic { get; set; }
    public string tenant_code { get; set; }
    public int year { get; set; }
    public List<int>? promotionIds { get; set; }
    public ConfigMessage? config { get; set; }
    public GlobalMarkerSampleMessage? global_marker { get; set; }
    public List<ReportProgramPromotionMessageDtos>? data { get; set; }
}

public class ReportProgramPromotionMessageDtos
{
    public string? start_date { get; set; }
    public string? end_date { get; set; }
    public int? id_promotion { get; set; }
    public string? name_promotion { get; set; }
    public int? number_join { get; set; }
    public decimal? increase_revenue { get; set; }
    public decimal? expense_promotion { get; set; }
}
