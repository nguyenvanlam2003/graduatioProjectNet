using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GolfService.Application.Common.Dtos.Reports.CourseMembershipSummary.ResponseDto
{
    public class ReportCourseMemberDto
    {
        public int stt { get; set; }
        public string? month_year { get; set; }
        public string? name { get; set; }
        public decimal? total_revenue { get; set; }
        public decimal? performance { get; set; }
        public int? rank { get; set; }
        public int? quantity { get; set; }
    }
}
