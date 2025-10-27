namespace GolfService.Application.Common.Dtos.Reports.RatioNewRenew
{
    public class ReportProportionNewRenewDto
    {
        public string? month_year { get; set; }
        public int? id_hlv { get; set; }
        public string? name_hlv { get; set; }
        public string? type_package { get; set; } // 1: new, 2: renew
        public int? total_number_package { get; set; }
        public decimal? total_revenue { get; set; }
        public decimal? proportion { get; set; }
    }

    public class ReportProportionNewRenewReverseDto
    {
        public string? month_year { get; set; }
        public int? id_hlv { get; set; }
        public string? name_hlv { get; set; }
        public string? name_member { get; set; }
        public string? package_lesson { get; set; }
        public string ? type_package { get; set; } // 1: new, 2: renew
    }
}
