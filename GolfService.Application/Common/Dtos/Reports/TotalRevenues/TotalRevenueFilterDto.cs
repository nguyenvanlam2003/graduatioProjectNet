using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Swashbuckle.AspNetCore.Annotations;

namespace GolfService.Application.Common.Dtos.Reports.TotalRevenues
{
    public class TotalRevenueFilterDto
    {
        [SwaggerParameter("Ngày bắt đầu, định dạng yyyy-MM-dd")]
        public string? fromDate { get; set; } = "";
        [SwaggerParameter("Ngày kết thúc, định dạng yyyy-MM-dd")]
        public string? toDate { get; set; } = "";
        [SwaggerParameter("Lọc theo phuong thức thanh toán")]
        public List<string>? payment_methods { get; set; }
        public uint? tenant_id { get; set; } = 1u;
        public List<int>? branch_ids { get; set; }

    }
}
