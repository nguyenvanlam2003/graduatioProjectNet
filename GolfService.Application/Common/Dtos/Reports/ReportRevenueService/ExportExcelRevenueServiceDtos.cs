namespace GolfService.Application.Common.Dtos.Reports.ReportRevenueService;
public class CustomReturnDataExcel<T>
{
    public Configs? config { get; set; }
    public GlobalMarkerSample? global_marker { get; set; }
    public T? data { get; set; }
}

public class Configs
{
    public string? template_file { get; set; }
    public string? file_name { get; set; }
    public string? topic { get; set; }
    public string? tenant_code { get; set; }
    public double? template_level { get; set; }
    public string? file_path { get; set; }
    public string? dir_template { get; set; }
    public string? dir_tmp { get; set; }
}

public class GlobalMarkerSample
{
    public string? report_name { get; set; }
    public string? start_date { get; set; }
    public string? end_date { get; set; }
}
