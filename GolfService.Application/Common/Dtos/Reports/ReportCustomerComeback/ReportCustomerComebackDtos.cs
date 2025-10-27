namespace GolfService.Application.Common.Dtos.Reports.ReportCustomerComeback;
public class ReportCustomerComebackDtos
{
    public string? month_year { get; set; }
    public int? number_ticket_odd { get; set; }
    public int? number_customer { get; set; }
    public int? new_customers { get; set; }
    public int? comeback_customer { get; set; }
    public decimal? proportion_comeback { get; set; }
}
