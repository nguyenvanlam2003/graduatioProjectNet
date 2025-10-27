namespace GolfService.Application.Common.Dtos.Reports.ReportNumberProductLastYearThisYear;
public class ReportNumberProductLastYearThisYearDtos
{
    public int? year { get; set; }
    public int? service_id { get; set; }
    public string? type_services { get; set; }
    public int? number_sell_last_year { get; set; }
    public int? number_sell_this_year { get; set; }
    public decimal? growth { get; set; }
}
