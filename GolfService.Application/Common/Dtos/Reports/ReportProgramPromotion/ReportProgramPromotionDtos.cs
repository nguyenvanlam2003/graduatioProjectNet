namespace GolfService.Application.Common.Dtos.Reports.ReportProgramPromotion;
public class ReportProgramPromotionDtos
{
    public string? start_date { get; set; }
    public string? end_date { get; set; }
    public int? id_promotion { get; set; }
    public string? name_promotion { get; set; }
    public int? number_join { get; set; }
    public decimal? increase_revenue { get; set; }
    public decimal? expense_promotion { get; set; }
}
