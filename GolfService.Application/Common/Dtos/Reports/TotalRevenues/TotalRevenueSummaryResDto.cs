using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GolfService.Application.Common.Dtos.Reports.TotalRevenues
{
    public class TotalRevenueSummaryResDto
    {
        public decimal? sum_quantity { get; set; }
        public decimal? sum_final_amount { get; set; }
    }
}
