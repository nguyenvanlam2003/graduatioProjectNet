using GolfService.Share.MessageContract.Commons;

namespace GolfService.Share.MessageContract;
public class ExportExcelReportServiceMessage
{
    public string topic { get; set; }
    public string tenant_code { get; set; }
    public int year { get; set; }
    public int by_month_or_precious { get; set; }
    public ConfigMessage? config { get; set; }
    public GlobalMarkerSampleMessage? global_marker { get; set; }
    public List<ReportRevenueServiceMessage>? data { get; set; }
}


public class ReportRevenueServiceMessage
{
    public string? month_and_quarter { get; set; }
    public decimal? member { get; set; }
    public decimal? lesson_packages { get; set; }
    public decimal? nine_hole { get; set; }
    public decimal? trackman_range { get; set; }
    public decimal? combo_nine_hole_and_tm { get; set; }
    public decimal? caddie { get; set; }
    public decimal? @event { get; set; }
    public decimal? other { get; set; }
    public decimal? total_revenue { get; set; }
}
