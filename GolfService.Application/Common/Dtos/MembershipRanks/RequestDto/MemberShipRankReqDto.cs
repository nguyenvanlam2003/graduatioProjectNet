using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Swashbuckle.AspNetCore.Annotations;

namespace GolfService.Application.Common.Dtos.MembershipRanks.RequestDto
{
    public class MemberShipRankReqDto
    {
        public uint? id { get; set; }
        public string? name { get; set; }
        public string? description { get; set; }
        [SwaggerParameter("Giảm giá của hạng hội viên")]
        public decimal? discount { get; set; } = 0;
        [SwaggerParameter("Loại giảm giá")]
        public string? discount_type { get; set; } = "fixed"; // Giảm giá theo phần trăm hay số tiền
        [SwaggerParameter("Số tiền tối thiểu của hạng hội viên")]
        public decimal? min_amount { get; set; }
        [SwaggerParameter("Số tiền tối đa của hạng hội viên")]
        public decimal? max_amount { get; set; }
        public int? is_active { get; set; } = 1;
        public uint? tenant_id { get; set; } = 1;
        public uint? branch_id { get; set; } = 1;
    }
}
