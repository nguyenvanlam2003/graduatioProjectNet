using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Swashbuckle.AspNetCore.Annotations;

namespace GolfService.Application.Common.Dtos.Booking_pitch.RequestDto
{
    public class PaymentTicketEventReqDto
    {
       
        public uint? booking_id { get; set; } 
        public uint? member_id { get; set; } // Id của thành viên, mặc định là null      
        public decimal? member_payment { get; set; } = 0; // Số tiền thanh toán của thành viên, mặc định là 0
        public string? payment_method { get; set; } // Phương thức thanh toán, mặc định là null (có thể là debit, credit, cash, v.v.)
        public string? payment_type { get; set; } // Trạng thái thanh toán, mặc định là null (có thể là cash, credit, v.v.)
        public uint? user_id { get; set; } = 21; // Id của người dùng, mặc định là 21
        public uint? tenant_id { get; set; } = 1; // Id của tenant, mặc định là 1
        public uint? branch_id { get; set; }
        public uint? employee_id { get; set; } // Id của nhân viên, mặc định là null
        public uint? is_app { get; set; } = 0; // Xác định xem yêu cầu có đến từ ứng dụng hay không, mặc định là 0 (không phải từ ứng dụng)
    }
}
