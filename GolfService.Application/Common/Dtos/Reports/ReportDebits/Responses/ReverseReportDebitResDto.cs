using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GolfService.Application.Common.Dtos.Reports.ReportDebits.Responses
{
    public class ReverseReportDebitResDto
    {
        public int? stt { get; set; }
        public int? id { get; set; }
        public string? transaction_code { get; set; }
        public string? date { get; set; }
        public string? note { get; set; }
        public decimal? during_debit_money { get; set; }
        public decimal? during_no_debit_money { get; set; }
    }
}
