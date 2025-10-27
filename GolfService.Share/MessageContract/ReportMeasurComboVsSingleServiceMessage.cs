using GolfService.Share.MessageContract.Commons;

namespace GolfService.Share.MessageContract;
public class ReportMeasurComboVsSingleServiceMessage
{
    public string topic { get; set; }
    public string tenant_code { get; set; }
    public int year { get; set; }
    public int by_month_or_precious { get; set; }
    public ConfigMessage? config { get; set; }
    public GlobalMarkerSampleMessage? global_marker { get; set; }
    public List<ReportMeasurComboVsSingleServiceMessageDtos>? data { get; set; }
}
public class ReportMeasurComboVsSingleServiceMessageDtos
{
    public string? month_year { get; set; }
    public int? total_number_tickket_sell { get; set; }
    public decimal? combo_ticket_percentage { get; set; }
    public decimal? revenue_combo { get; set; }
}
