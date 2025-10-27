using GolfService.Share.MessageContract.Commons;

namespace GolfService.Share.MessageContract;
public class ReportAnalyzePeakHourRetailMessage
{
    public string topic { get; set; }
    public string tenant_code { get; set; }
    public DateTime start_date { get; set; }
    public DateTime end_date { get; set; }
    public ConfigMessage? config { get; set; }
    public GlobalMarkerSampleMessage? global_marker { get; set; }
    public List<ReportAnalyzePeakHourRetailMessageDtos>? data { get; set; }
}
public class ReportAnalyzePeakHourRetailMessageDtos
{
    public string? time_frame { get; set; }
    public int? number_ticket_trackman_range { get; set; }
    public int? number_ticket_teetime { get; set; }
    public int? total_number { get; set; }
}
