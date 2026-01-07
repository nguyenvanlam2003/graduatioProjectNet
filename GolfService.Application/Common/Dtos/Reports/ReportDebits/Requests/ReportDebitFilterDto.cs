using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GolfService.Application.Common.Dtos.Reports.ReportDebits.Requests
{
    public class ReportDebitFilterDto : BaseRequestDto
    {
        public List<uint>? branch_ids { get; set; }
        public string? search { get; set; }
    }
}
