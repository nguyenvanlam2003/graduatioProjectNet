using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Swashbuckle.AspNetCore.Annotations;

namespace GolfService.Application.Common.Dtos.Reports.ReportDebits.Requests
{
    public class ReverseReportDebitFilterDto
    {
        public int? id { get; set; }
        public List<int>? branch_ids { get; set; }
        public int? tenant_id { get; set; } = 1;
        [SwaggerParameter("Ngày bắt đầu, định dạng yyyy-MM-dd")]
        public string? fromDate { get; set; } = "";
        [SwaggerParameter("Ngày kết thúc, định dạng yyyy-MM-dd")]
        public string? toDate { get; set; } = "";
    }
}
