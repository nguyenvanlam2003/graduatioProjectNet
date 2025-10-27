using System.Collections.Generic;
using GolfService.Share.MessageContract.Commons;

namespace GolfService.Share.MessageContract
{
    public class ReportTeachingAssistantDailyScheduleMessage
    {
        public string topic { get; set; } = "";
        public string tenant_code { get; set; } = "";
        public string start_date { get; set; } = ""; 
        public string end_date   { get; set; } = "";
        public int[]? assistant_ids { get; set; }
        public int[]? coach_ids     { get; set; }
        public decimal? hours_from  { get; set; }
        public decimal? hours_to    { get; set; }

        public ExportConfig config { get; set; } = new();
        public ExportGlobalMarker global_marker { get; set; } = new();
        public List<Row> data { get; set; } = new();

        public class Row
        {
            public string? Date { get; set; }
            public string? Assistant { get; set; }
            public string? Coach { get; set; }
            public string? Member { get; set; }
            public string? Package { get; set; }
            public string? TimeIn { get; set; }
            public string? TimeOut { get; set; }
            public decimal? Hours { get; set; }
            public string? Status { get; set; }
        }
    }

    public class ExportConfig
    {
        public string template_file { get; set; } = "";
        public string file_name { get; set; } = "";
        public string topic { get; set; } = "";
        public string tenant_code { get; set; } = "";
        public double template_level { get; set; }
        public string file_path { get; set; } = "";
        public string dir_template { get; set; } = "";
        public string dir_tmp { get; set; } = "";
    }

    public class ExportGlobalMarker
    {
        public string report_name { get; set; } = "";
        public string start_date  { get; set; } = "";
        public string end_date    { get; set; } = "";
    }
}