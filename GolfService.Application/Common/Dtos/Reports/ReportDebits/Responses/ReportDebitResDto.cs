using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GolfService.Application.Common.Dtos.Reports.ReportDebits.Responses
{
    public class ReportDebitResDto
    {
        public int? stt { get; set; }
        public int? id { get; set; }
        public string? member_code { get; set; }
        public string? full_name { get; set; }
        public decimal? prev_debit_money { get; set; }
        public decimal? prev_no_debit_money { get; set; }
        public decimal? during_debit_money { get; set; }
        public decimal? during_no_debit_money { get; set; }
        public decimal? end_debit_money { get; set; }
        public decimal? end_no_debit_money { get; set; }
    }
}
