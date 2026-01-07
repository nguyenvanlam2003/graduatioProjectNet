using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GolfService.Application.Common.Dtos.Booking_pitch.Response
{
    public class CancelResDto
    {
        public uint? id { get; set; }
        public string? code { get; set; }
        public decimal? deposit_amount { get; set; }
        public decimal? final_total_amount { get; set; }
        public decimal? member_payment { get; set; }
        public int? is_cancel { get; set; }
        public uint? tenant_id { get; set; }
        public uint? branch_id { get; set; }
        public uint? employee_id { get; set; }
        public uint? user_id { get; set; }
        public uint? member_id { get; set; }
        public uint? order_id { get; set; }
    }
}
