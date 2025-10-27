using GolfService.Share.MessageContract.Commons;

namespace GolfService.Share.MessageContract;
public class ReportProportionNewRenewMessage
{
    public string topic { get; set; }
    public string tenant_code { get; set; }
    public int year { get; set; }
    public int by_month_or_precious { get; set; }
    public List<int>? employeeIds { get; set; }
    public int? type_package { get; set; } // 1: new, 2: renew
    public ConfigMessage? config { get; set; }
    public GlobalMarkerSampleMessage? global_marker { get; set; }
    public List<ReportProportionNewRenewMessageDto>? data { get; set; }
}

public class ReportProportionNewRenewMessageDto
{
    public string? month_year { get; set; }
    public int? id_hlv { get; set; }
    public string? name_hlv { get; set; }
    public string? type_package { get; set; } // 1: new, 2: renew
    public int? total_number_package { get; set; }
    public decimal? total_revenue { get; set; }
    public decimal? proportion { get; set; }
}


public class ReportProportionNewRenewReverseMessage
{
    public string topic { get; set; }
    public string tenant_code { get; set; }
    public int id_hlv { get; set; }
    public string by_month_or_precious { get; set; }
    public string? type_package { get; set; } // 1: new, 2: renew
    public ConfigMessage? config { get; set; }
    public GlobalMarkerSampleMessage? global_marker { get; set; }
    public List<ReportProportionNewRenewReverseMessageDto>? data { get; set; }
}

public class ReportProportionNewRenewReverseMessageDto
{
    public string? month_year { get; set; }
    public int? id_hlv { get; set; }
    public string? name_hlv { get; set; }
    public string? name_member { get; set; }
    public string? package_lesson { get; set; }
    public string? type_package { get; set; } // 1: new, 2: renew
}
