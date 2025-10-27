namespace GolfService.Share.MessageContract.Commons;
public class ConfigMessage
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

public class GlobalMarkerSampleMessage
{
    public string? report_name { get; set; }
    public string? start_date { get; set; }
    public string? end_date { get; set; }
}

