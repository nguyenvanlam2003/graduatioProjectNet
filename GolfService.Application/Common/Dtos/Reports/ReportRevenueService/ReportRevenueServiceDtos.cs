namespace GolfService.Application.Common.Dtos.Reports.ReportRevenueService;


public class CustomReportResponse<T>
{
    public int? status { get; set; }
    public string? message { get; set; }
    public T? data { get; set; }
}

public class ReportRevenueServiceResponse
{
    public string? month_and_quarter { get; set; }
    public decimal? member { get; set; }
    public decimal? lesson_packages { get; set; }
    public decimal? nine_hole { get; set; }
    public decimal? trackman_range { get; set; }
    public decimal? combo_nine_hole_and_tm { get; set; }
    public decimal? caddie { get; set; }
    public decimal? @event { get; set; }
    public decimal? total_transaction { get; set; }
    public decimal? other { get; set; }
    public decimal? total_ticket_odd { get; set; }
    public decimal? total_revenue { get; set; }
}
