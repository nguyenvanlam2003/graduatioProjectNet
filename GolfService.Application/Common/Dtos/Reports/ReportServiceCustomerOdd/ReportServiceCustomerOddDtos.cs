namespace GolfService.Application.Common.Dtos.Reports.ReportServiceCustomerOdd;
public class ReportServiceCustomerOddDto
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

public class ReportServiceCustomerOddReverseDto
{
    public string? day_month_year { get; set; }
    public string? customer_name { get; set; }
    public string? customer_tel { get; set; }
    public string? type_service { get; set; }
    public decimal? total_revenue { get; set; }
}
