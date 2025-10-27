using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GolfService.Application.Common.Dtos.Booking_pitch.RequestDto
{
    public class VerifyPaymentAdminReqDto
    {
        public uint booking_id { get; set; }  // Id của lịch đặt sân
        public string? code { get; set; }
        public uint? member_id { get; set; }  // Id của thành viên, mặc định là null
        public decimal? member_payment { get; set; }  // Số tiền thanh toán của thành viên, mặc định là 0
        public uint? tenant_id { get; set; } = 1; // Id của tenant, mặc định là 1
        public uint? user_id { get; set; } = 21;

    }
}
