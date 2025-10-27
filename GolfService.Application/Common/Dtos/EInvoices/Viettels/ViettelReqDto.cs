using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Swashbuckle.AspNetCore.Annotations;

namespace GolfService.Application.Common.Dtos.EInvoices.Viettels
{
    public class ViettelReqDto
    {
        public List<int> invoice_ids { get; set; }
        [SwaggerParameter(Description = " booking-pitch: xuất hóa đơn đặt sân , gym_order: xuất hóa đơn cho hợp đồng gym ")]
        public string type_name { get; set; }
        public int tenant_id { get; set; } = 1;
    }
}
