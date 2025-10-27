using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GolfService.Application.Common.Dtos.Booking_pitch.RequestDto
{
    public class CancelReqDto
    {
        public uint? id { get; set; } // 
        public uint? member_id { get; set; }
        public string? booking_code { get; set; }
        public string? payment_code { get; set; }   
        public string? payment_method { get; set; }
        public decimal? total_money { get; set; }
        public string? payment_type { get; set; }
        public string? payment_reason { get; set; }
        public uint? tenant_id { get; set; }
        public uint? branch_id { get; set; }
        public uint? employee_id { get; set; }
        public uint? user_id { get; set; }
        public uint? is_app { get; set; } = 0; // Xác định xem yêu cầu có đến từ ứng dụng hay không, mặc định là 0 (không phải từ ứng dụng)
    }
}
