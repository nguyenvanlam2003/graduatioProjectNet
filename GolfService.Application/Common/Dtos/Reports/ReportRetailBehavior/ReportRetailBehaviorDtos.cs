namespace GolfService.Application.Common.Dtos.Reports.ReportRetailBehavior;
public class ReportRetailBehaviorDtos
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
