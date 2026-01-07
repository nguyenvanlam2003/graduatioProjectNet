using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GolfService.Application.Common.Dtos.Reports.TotalRevenues
{
    public class TotalRevenueServiceResDto
    {
        public int? stt { get; set; }
        public uint? id { get; set; }
        public string? code { get; set; }
        public uint? member_id { get; set; }
        public string? full_name { get; set; }
        public uint? product_id { get; set; }
        public string? product_name { get; set; }
        public decimal? total_amount { get; set; }
        public decimal? discount_amount { get; set; }
        public decimal? total_amount_before_vat { get; set; }
        public decimal? VAT { get; set; }
        public decimal? final_total_amount { get; set; }
        public decimal? quantity { get; set; }
        public string? payment_method { get; set; }
        public string? branch_name { get; set; }
    }
}
